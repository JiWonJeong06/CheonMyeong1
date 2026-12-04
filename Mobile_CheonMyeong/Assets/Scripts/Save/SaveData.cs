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
        /// <summary>오색천 (영력 15·30레벨 재료)</summary>
        public int ohsaekcheon;
        /// <summary>캐릭터별 영력 레벨 (없으면 1)</summary>
        public List<HeroLevelEntry> heroLevels = new List<HeroLevelEntry>();

        [Serializable]
        public class HeroLevelEntry
        {
            public string id;
            public int level = 1;
        }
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
        /// <summary>공유 장비 가방 (모든 캐릭터가 같이 씀)</summary>
        public List<EquipItem> equipment = new List<EquipItem>();
        /// <summary>마지막으로 준 장비 번호</summary>
        public int nextEquipId;
        /// <summary>등급별 합성 연속 실패 수 (0번 = 일반 → 희귀). 성공하면 0.</summary>
        public List<int> synthFails = new List<int>();

        /// <summary>다이아: 무료(클리어 · 출석)와 유료(인앱 결제, 아직 없음)를 따로 둔다. 쓸 때는 무료부터.</summary>
        public int diamondFree;
        public int diamondPaid;
        /// <summary>최초 클리어 보상을 받은 맵 id</summary>
        public List<string> firstClearRewards = new List<string>();
        /// <summary>상점 오색천: 마지막으로 산 날짜(yyyy-MM-dd, 기기 날짜)와 그날 산 개수</summary>
        public string ohsaekBuyDay = "";
        public int ohsaekBought;
        /// <summary>월간 출석: 달(yyyy-MM), 그달 받은 칸 수, 마지막으로 받은 날짜</summary>
        public string attendMonth = "";
        public int attendCount;
        public string attendLastDay = "";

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
            if (ohsaekcheon < 0) ohsaekcheon = 0;
            if (heroLevels == null) heroLevels = new List<HeroLevelEntry>();
            if (equipment == null) equipment = new List<EquipItem>();
            equipment.RemoveAll(e => e == null);
            if (synthFails == null) synthFails = new List<int>();
            foreach (var e in equipment)
            {
                if (e.subs == null) e.subs = new List<EquipSubLine>();
                if (e.owner == null) e.owner = "";
                if (e.mainUps != e.enhance) e.mainUps = e.enhance; // 주 스탯은 강화마다 오른다 (예전 저장 고침)
                if (e.id > nextEquipId) nextEquipId = e.id;
            }
            if (firstClearRewards == null) firstClearRewards = new List<string>();
            if (diamondFree < 0) diamondFree = 0;
            if (diamondPaid < 0) diamondPaid = 0;
            if (ohsaekBuyDay == null) ohsaekBuyDay = "";
            if (attendMonth == null) attendMonth = "";
            if (attendLastDay == null) attendLastDay = "";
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

        public int HeroLevel(string id)
        {
            foreach (var h in heroLevels)
                if (h != null && h.id == id) return Mathf.Max(1, h.level);
            return 1;
        }

        /// <summary>영력 레벨업: 엽전·오색천을 함께 쓰고 레벨을 하나 올린다. 모자라면 false.</summary>
        public bool TryLevelUpHero(string id, int yeopjeonCost, int ohsaekcheonCost)
        {
            if (yeopjeonCost < 0 || ohsaekcheonCost < 0 || yeopjeon < yeopjeonCost || ohsaekcheon < ohsaekcheonCost)
                return false;
            yeopjeon -= yeopjeonCost;
            ohsaekcheon -= ohsaekcheonCost;
            HeroLevelEntry entry = null;
            foreach (var h in heroLevels)
                if (h != null && h.id == id) entry = h;
            if (entry == null) heroLevels.Add(entry = new HeroLevelEntry { id = id, level = 1 });
            entry.level = Mathf.Max(1, entry.level) + 1;
            Save();
            return true;
        }

        /// <summary>개발자 키: 오색천 더하기/빼기 (0 아래로는 안 내려감)</summary>
        public void DebugAdjustOhsaekcheon(int delta)
        {
            ohsaekcheon = Mathf.Max(0, ohsaekcheon + delta);
            Save();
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

        public int SynthFails(int grade) => grade >= 0 && grade < synthFails.Count ? synthFails[grade] : 0;

        public void SetSynthFails(int grade, int count)
        {
            if (grade < 0) return;
            while (synthFails.Count <= grade) synthFails.Add(0);
            synthFails[grade] = Mathf.Max(0, count);
        }

        // ───── 다이아 ─────

        public int Diamonds => diamondFree + diamondPaid;

        public void AddFreeDiamond(int amount, bool save = true)
        {
            if (amount <= 0) return;
            diamondFree += amount;
            if (save) Save();
        }

        /// <summary>다이아를 쓴다: 무료부터, 모자라면 유료 (청약철회 대비 2026-12-04 결정)</summary>
        public bool TrySpendDiamond(int amount, bool save = true)
        {
            if (amount < 0 || Diamonds < amount) return false;
            int free = Mathf.Min(diamondFree, amount);
            diamondFree -= free;
            diamondPaid -= amount - free;
            if (save) Save();
            return true;
        }

        /// <summary>개발자 키: 무료 다이아 더하기/빼기</summary>
        public void DebugAdjustDiamond(int delta)
        {
            diamondFree = Mathf.Max(0, diamondFree + delta);
            Save();
        }

        // ───── 날짜 (기기 시계 기준) ─────

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static string ThisMonth => DateTime.Now.ToString("yyyy-MM");

        // ───── 상점 오색천 ─────

        public int OhsaekBoughtToday => ohsaekBuyDay == Today ? ohsaekBought : 0;

        /// <summary>다이아로 오색천 1개 (하루 limit개까지)</summary>
        public bool TryBuyOhsaekcheon(int price, int limit)
        {
            if (OhsaekBoughtToday >= limit || !TrySpendDiamond(price, false)) return false;
            if (ohsaekBuyDay != Today) { ohsaekBuyDay = Today; ohsaekBought = 0; }
            ohsaekBought++;
            ohsaekcheon++;
            Save();
            return true;
        }

        // ───── 월간 출석 ─────

        /// <summary>이번 달에 받은 칸 수 (달이 바뀌면 0)</summary>
        public int AttendanceProgress => attendMonth == ThisMonth ? attendCount : 0;

        public bool CanClaimAttendance(int days) => attendLastDay != Today && AttendanceProgress < days;

        /// <summary>오늘 칸을 받은 것으로 적는다 (저장은 보상을 준 뒤 부르는 쪽에서). 받은 칸 번호(0부터)를 돌려준다.</summary>
        public int MarkAttendance()
        {
            int index = AttendanceProgress;
            attendMonth = ThisMonth;
            attendCount = index + 1;
            attendLastDay = Today;
            return index;
        }

        /// <summary>개발자 키: 오늘 출석을 아직 안 받은 것으로 (다음 칸을 바로 받아 보기)</summary>
        public void DebugRewindAttendanceDay()
        {
            attendLastDay = "";
            Save();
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
