using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central skill & XP system.
/// - Skills have XP and Level.
/// - Uses an OSRS-like exponential XP curve.
/// - Emits OnSkillsChanged when anything updates.
/// Attach to the Player.
/// </summary>
public class PlayerSkills : MonoBehaviour
{
    public static PlayerSkills Instance { get; private set; }

    public enum SkillId
    {
        Combat,
        Mining,
        Forging,
        Tracking,
        Thaumaturgy,
        Modification,
        Forestry,
        Quarrying
        // add more later
    }

    [Serializable]
    public class SkillState
    {
        public SkillId id;
        public int level;
        public float xp;
    }

    [Header("Skill Config")]
    public int maxLevel = 100;

    [Tooltip("Base skills the player starts with.")]
    public SkillState[] startingSkills;

    public event Action OnSkillsChanged;

    private readonly Dictionary<SkillId, SkillState> _skills = new Dictionary<SkillId, SkillState>();
    private float[] _xpTable; // xp needed to reach each level index

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildXpTable();
        InitSkills();
    }

    private void BuildXpTable()
    {
        _xpTable = new float[maxLevel + 2];

        // Level 1 always requires 0 XP
        _xpTable[1] = 0f;

        float xp = 0f;

        // OSRS-like formula (approx) starting from level 2
        for (int level = 2; level <= maxLevel; level++)
        {
            int n = level - 1;
            xp += Mathf.Floor(n + 300f * Mathf.Pow(2f, n / 7f));
            _xpTable[level] = Mathf.Floor(xp / 4f);
        }
    }

    private void InitSkills()
    {
        _skills.Clear();

        // Seed initial skills from inspector config
        if (startingSkills != null)
        {
            foreach (var s in startingSkills)
            {
                if (_skills.ContainsKey(s.id)) continue;

                var copy = new SkillState
                {
                    id = s.id,
                    xp = Mathf.Max(0, s.xp),
                    level = Mathf.Max(1, s.level)
                };

                // Clamp level based on XP
                int correctLevel = GetLevelForXp(copy.xp);
                if (correctLevel > copy.level)
                    copy.level = correctLevel;

                _skills[copy.id] = copy;
            }
        }

        // Ensure all defined SkillId entries exist at least at level 1
        foreach (SkillId id in Enum.GetValues(typeof(SkillId)))
        {
            if (_skills.ContainsKey(id)) continue;

            _skills[id] = new SkillState
            {
                id = id,
                level = 1,
                xp = 0f
            };
        }

        OnSkillsChanged?.Invoke();
    }

    public IReadOnlyDictionary<SkillId, SkillState> Skills => _skills;

    public SkillState GetSkill(SkillId id)
    {
        if (_skills.TryGetValue(id, out var s))
            return s;
        return null;
    }

    /// <summary>
    /// Adds XP to a skill and recalculates its level.
    /// </summary>
    public void AddXp(SkillId id, float amount)
    {
        if (amount <= 0) return;

        if (!_skills.TryGetValue(id, out var s))
        {
            s = new SkillState { id = id, level = 1, xp = 0f };
            _skills[id] = s;
        }

        s.xp += amount;
        int newLevel = GetLevelForXp(s.xp);

        if (newLevel != s.level)
        {
            s.level = newLevel;
            Debug.Log($"[Skills] {id} leveled up to {s.level} (XP={s.xp})");
        }

        OnSkillsChanged?.Invoke();
    }

    public int GetLevelForXp(float xp)
    {
        // Find highest level whose required XP <= xp
        int level = 1;
        for (int i = 1; i <= maxLevel; i++)
        {
            if (xp >= _xpTable[i])
                level = i;
            else
                break;
        }
        return level;
    }

    public float GetXpForLevel(int level)
    {
        level = Mathf.Clamp(level, 1, maxLevel);
        return _xpTable[level];
    }
}
