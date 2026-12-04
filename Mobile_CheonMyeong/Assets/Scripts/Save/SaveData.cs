using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 기기 안에 남기는 진행 기록: 엽전, 해금한 캐릭터, 선택한 캐릭터, 신내림 칸, 스토리 열람.
    /// 개인정보는 넣지 않는다. Application.persistentDataPath/save.json 한 파일 (앱을 지우면 사라진다).
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int yeopjeon;
        public string selectedCharacter = "hayoung";
        public List<string> unlockedCharacters = new List<string> { "hayoung" };
        /// <summary>"캐릭터id:칸번호" 형태로 연 신내림 칸</summary>
        public List<string> openedNodes = new List<string>();
        /// <summary>클리어한 맵 id (스토리 보관함 열람 조건)</summary>
        public List<string> clearedMaps = new List<string>();
        /// <summary>소리 설정 (일시정지 창)</summary>
        public bool bgmOn = true;
        public bool sfxOn = true;
        /// <summary>음량 0~1 (설정 창·일시정지 창 슬라이더). 기본 = 배경음 70%, 효과음 90%</summary>
        public float bgmVolume = 0.7f;
        public float sfxVolume = 0.9f;
        /// <summary>진동 설정 (로비 설정 창). 값만 저장하고 아직 진동을 쓰는 곳은 없다.</summary>
        public bool vibrationOn = true;

        const string FileName = "save.json";
        static SaveData _current;

        public static event Action Changed;

        public static SaveData Current
        {
            get
            {
                if (_current == null)
                    _current = Load();
                return _current;
            }
        }

        static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        static SaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    if (data != null)
                    {
                        data.Repair();
                        return data;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장 파일을 읽지 못해 새로 시작합니다: " + e.Message);
            }
            var fresh = new SaveData();
            fresh.Repair();
            return fresh;
        }

        void Repair()
        {
            if (unlockedCharacters == null) unlockedCharacters = new List<string>();
            if (!unlockedCharacters.Contains("hayoung")) unlockedCharacters.Add("hayoung");
            if (openedNodes == null) openedNodes = new List<string>();
            if (clearedMaps == null) clearedMaps = new List<string>();
            if (string.IsNullOrEmpty(selectedCharacter)) selectedCharacter = "hayoung";
            if (yeopjeon < 0) yeopjeon = 0;
            bgmVolume = Mathf.Clamp01(bgmVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
        }

        public void Save()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(this, true));
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("저장하지 못했습니다: " + e.Message);
            }
            Changed?.Invoke();
        }

        /// <summary>개발자 키 Shift+F12: 저장 데이터를 모두 처음 상태로 (엽전·해금·신내림·스토리·클리어·설정)</summary>
        public static void DebugResetAll()
        {
            var fresh = new SaveData();
            fresh.Repair();
            _current = fresh;
            fresh.Save();
        }

        public void AddYeopjeon(int amount)
        {
            if (amount <= 0) return;
            yeopjeon += amount;
            Save();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || yeopjeon < amount) return false;
            yeopjeon -= amount;
            Save();
            return true;
        }

        public bool IsUnlocked(string characterId) => unlockedCharacters.Contains(characterId);
        public bool IsNodeOpen(string characterId, int node) => openedNodes.Contains(characterId + ":" + node);
        public bool IsMapCleared(string mapId) => clearedMaps.Contains(mapId);

        public void Unlock(string characterId)
        {
            if (!unlockedCharacters.Contains(characterId)) unlockedCharacters.Add(characterId);
            Save();
        }

        public void OpenNode(string characterId, int node)
        {
            string key = characterId + ":" + node;
            if (!openedNodes.Contains(key)) openedNodes.Add(key);
            Save();
        }

        public void MarkMapCleared(string mapId)
        {
            if (!clearedMaps.Contains(mapId)) clearedMaps.Add(mapId);
            Save();
        }

        /// <summary>개발자 키 F3/F4: 엽전을 늘리거나 줄인다 (0 밑으로는 안 감)</summary>
        public void DebugAdjustYeopjeon(int delta)
        {
            yeopjeon = Mathf.Max(0, yeopjeon + delta);
            Save();
        }

        /// <summary>개발자 키 F8: 이 캐릭터의 신내림 칸을 모두 닫는다</summary>
        public void DebugResetNodes(string characterId)
        {
            openedNodes.RemoveAll(k => k.StartsWith(characterId + ":"));
            Save();
        }

        public void SetBgm(bool on) { bgmOn = on; Save(); }
        public void SetSfx(bool on) { sfxOn = on; Save(); }
        public void SetVibration(bool on) { vibrationOn = on; Save(); }

        /// <summary>슬라이더를 끄는 동안엔 값만 바꾸고(save=false), 손을 뗄 때 파일에 쓴다</summary>
        public void SetBgmVolume(float v, bool save) { bgmVolume = Mathf.Clamp01(v); if (save) Save(); }
        public void SetSfxVolume(float v, bool save) { sfxVolume = Mathf.Clamp01(v); if (save) Save(); }

        public void SelectCharacter(string characterId)
        {
            selectedCharacter = characterId;
            Save();
        }
    }
}
