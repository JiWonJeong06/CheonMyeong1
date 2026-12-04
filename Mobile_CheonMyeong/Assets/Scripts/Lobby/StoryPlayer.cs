using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 스토리 컷신 (PC 천명 MapStoryScreen의 인트로 19줄, [컷신] 천명_인트로_261124 그대로).
    /// 하영은 왼쪽, 상대는 오른쪽. 말하는 사람은 밝고 크게, 듣는 사람은 어둡게.
    /// 억쇠 장면은 화면을 남색으로 덮고 가운데 억쇠. 화면을 누르면 다음 줄 (글자가 다 안 나왔으면 먼저 다 보여 줌).
    /// </summary>
    public class StoryPlayer : MonoBehaviour
    {
        public enum Speaker { Right = 1, Left = 2, Other = 3 }

        [Serializable]
        public class Line
        {
            public Speaker speaker = Speaker.Left;
            [Tooltip("Other일 때 이름 (억쇠는 ???)")]
            public string speakerName;
            [Tooltip("적이 말하면 이름이 붉게")]
            public bool enemy;
            [TextArea] public string text;
            [Tooltip("이 줄부터 왼쪽 캐릭터 id. 비우면 그대로")]
            public string leftCharacterId;
            [Tooltip("이 줄부터 오른쪽 캐릭터 id. 비우면 그대로")]
            public string rightCharacterId;
            [Tooltip("억쇠 장면 (남색 그림자 + 가운데 억쇠)")]
            public bool eoksoeScene;
            [Tooltip("이 줄이 시작될 때 화면을 흔든다")]
            public bool shake;
        }

        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Image leftImage;
        [SerializeField] Image rightImage;
        [SerializeField] GameObject eoksoeScene;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text dialogueText;
        [SerializeField] Button nextButton;
        [SerializeField] Button skipButton;
        [SerializeField] RectTransform shakeTarget;
        [SerializeField, Min(1)] float charsPerSecond = 30f;
        [SerializeField] Color allyNameColor = new Color(0.2f, 0.3f, 0.6f, 1f);
        [SerializeField] Color enemyNameColor = new Color(0.6f, 0.1f, 0.1f, 1f);

        [SerializeField] List<Line> lines = new List<Line>
        {
            new Line { speaker = Speaker.Left, leftCharacterId = "hayoung", rightCharacterId = "parkgyuhyeok", text = "다 모였네요. 오늘 밤 순서, 다시 확인하겠습니다." },
            new Line { speaker = Speaker.Right, text = "(하품) …또 밤이냐. 해 좀 보고 죽자." },
            new Line { speaker = Speaker.Left, text = "해를 보려면 오늘 밤을 넘겨야죠. 동쪽부터 막습니다." },
            new Line { speaker = Speaker.Right, text = "알았다, 알았어. 앞은 내가 선다. 넌 뒤에서 판이나 짜." },
            new Line { speaker = Speaker.Right, rightCharacterId = "simyeore", text = "하영아. 너 또 아무것도 안 먹고 나왔지." },
            new Line { speaker = Speaker.Right, text = "(주먹밥을 내밀며) 하영아. 먹어. 안 먹으면 못 들어가." },
            new Line { speaker = Speaker.Left, text = "(굳은 채로 받는다) …감사합니다." },
            new Line { speaker = Speaker.Right, text = "그래, 그거면 됐어. 오늘도 같이 돌아오는 거야." },
            new Line { speaker = Speaker.Right, rightCharacterId = "imhun", text = "(장부를 넘기며) 어제 놓친 원귀가 많아. 장터 북쪽이 특히." },
            new Line { speaker = Speaker.Left, text = "북쪽은 제가 맡겠습니다. 임훈 님은—" },
            new Line { speaker = Speaker.Other, speakerName = "???", enemy = true, eoksoeScene = true, shake = true, text = "흐흐… 왔구나, 무당 것들." },
            new Line { speaker = Speaker.Right, eoksoeScene = true, text = "(장부를 덮으며) …저게 원한 덩어리야. 억쇠." },
            new Line { speaker = Speaker.Other, speakerName = "???", enemy = true, eoksoeScene = true, text = "이 장터에 쌓인 원한이 얼마인지 아느냐. 놓친 원귀 하나하나가 내 살이 된다." },
            new Line { speaker = Speaker.Right, rightCharacterId = "simyeore", eoksoeScene = true, text = "(부채를 펴며, 낮게) …지금 우리 애들 앞에서 배부르다고 한 거니?" },
            new Line { speaker = Speaker.Other, speakerName = "???", enemy = true, eoksoeScene = true, text = "많이 놓쳐라. 남길수록 나는 커진다. 해 뜨기 전에 다시 보자." },
            new Line { speaker = Speaker.Left, text = "…이번엔 하나도 놓치지 않습니다." },
            new Line { speaker = Speaker.Right, rightCharacterId = "imhun", text = "그럼 계산은 간단하네. 남기지 말 것." },
            new Line { speaker = Speaker.Right, text = "하영, 어디부터 칠 거야." },
            new Line { speaker = Speaker.Left, text = "북쪽입니다. (사인검을 뽑는다) 계획대로, 시작하죠." },
        };

        int _index;
        float _typed;
        string _leftId, _rightId;
        float _shake;
        Vector2 _shakeBase;
        Action _onEnd;

        void Awake()
        {
            if (nextButton != null) nextButton.onClick.AddListener(Next);
            if (skipButton != null) skipButton.onClick.AddListener(End);
            if (shakeTarget != null) _shakeBase = shakeTarget.anchoredPosition;
        }

        public void Play(Action onEnd)
        {
            _onEnd = onEnd;
            _index = 0;
            _leftId = _rightId = null;
            gameObject.SetActive(true);
            ShowLine();
        }

        void Update()
        {
            if (_index < lines.Count)
            {
                _typed += Time.unscaledDeltaTime * charsPerSecond;
                if (dialogueText != null)
                    dialogueText.maxVisibleCharacters = Mathf.FloorToInt(_typed);
            }
            if (shakeTarget != null)
            {
                if (_shake > 0f)
                {
                    _shake -= Time.unscaledDeltaTime;
                    shakeTarget.anchoredPosition = _shakeBase + UnityEngine.Random.insideUnitCircle * 6f;
                }
                else shakeTarget.anchoredPosition = _shakeBase;
            }
        }

        void Next()
        {
            if (_index >= lines.Count) return;
            int len = lines[_index].text != null ? lines[_index].text.Length : 0;
            if (_typed < len) { _typed = len; return; }
            _index++;
            if (_index >= lines.Count) End();
            else
            {
                Sound.Play(Sfx.PaperFlip, 1f, 0.6f);
                ShowLine();
            }
        }

        void End()
        {
            _index = lines.Count;
            var cb = _onEnd;
            _onEnd = null;
            cb?.Invoke();
        }

        void ShowLine()
        {
            var l = lines[_index];
            if (!string.IsNullOrEmpty(l.leftCharacterId)) _leftId = l.leftCharacterId == "-" ? null : l.leftCharacterId;
            if (!string.IsNullOrEmpty(l.rightCharacterId)) _rightId = l.rightCharacterId == "-" ? null : l.rightCharacterId;
            var left = catalog != null && _leftId != null ? catalog.FindById(_leftId) : null;
            var right = catalog != null && _rightId != null ? catalog.FindById(_rightId) : null;

            SetPortrait(leftImage, left, l.speaker == Speaker.Left, l.eoksoeScene);
            SetPortrait(rightImage, right, l.speaker == Speaker.Right, l.eoksoeScene);
            if (eoksoeScene != null) eoksoeScene.SetActive(l.eoksoeScene);

            string who = l.speaker == Speaker.Other ? l.speakerName : l.speaker == Speaker.Left ? left?.displayName : right?.displayName;
            if (nameText != null)
            {
                nameText.text = who ?? "";
                nameText.color = l.enemy ? enemyNameColor : allyNameColor;
                nameText.alignment = l.speaker == Speaker.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            }
            if (dialogueText != null)
            {
                dialogueText.text = l.text;
                dialogueText.maxVisibleCharacters = 0;
            }
            _typed = 0f;
            if (l.shake) _shake = 0.4f;
        }

        static void SetPortrait(Image img, CharacterCatalog.CharacterEntry c, bool speaking, bool dark)
        {
            if (img == null) return;
            bool has = c != null && c.lobbyIdleFrames != null && c.lobbyIdleFrames.Length > 0;
            img.enabled = has;
            if (!has) return;
            img.sprite = c.lobbyIdleFrames[0];
            float b = speaking ? (dark ? 0.8f : 1f) : (dark ? 0.32f : 0.5f);
            img.color = new Color(b, b, b, 1f);
            // 왼쪽 그림은 좌우 반전(scale.x < 0)으로 두었으니 부호는 지킨다
            float sx = Mathf.Sign(img.rectTransform.localScale.x);
            float s = speaking ? 1.08f : 1f;
            img.rectTransform.localScale = new Vector3(sx * s, s, 1f);
        }
    }
}
