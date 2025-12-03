using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays all skills and their current level/XP.
/// Attach to Panel_Skills and assign skillsText.
/// </summary>
public class SkillsUI : MonoBehaviour
{
    public Text skillsText; // or TMP_Text if you're on TextMeshPro

    private void OnEnable()
    {
        if (PlayerSkills.Instance != null)
        {
            PlayerSkills.Instance.OnSkillsChanged += Refresh;
            Refresh();
        }
    }

    private void OnDisable()
    {
        if (PlayerSkills.Instance != null)
        {
            PlayerSkills.Instance.OnSkillsChanged -= Refresh;
        }
    }

    private void Refresh()
    {
        if (skillsText == null || PlayerSkills.Instance == null)
            return;

        var sb = new StringBuilder();

        foreach (var kvp in PlayerSkills.Instance.Skills)
        {
            var skill = kvp.Value;
            int level = skill.level;
            float xp = skill.xp;
            float xpForThisLevel = PlayerSkills.Instance.GetXpForLevel(level);
            float xpForNextLevel = PlayerSkills.Instance.GetXpForLevel(Mathf.Min(level + 1, PlayerSkills.Instance.maxLevel));
            float xpIntoLevel = xp - xpForThisLevel;
            float xpNeeded = Mathf.Max(1f, xpForNextLevel - xpForThisLevel);

            sb.AppendLine(
                $"{skill.id}: Lvl {level} ({xpIntoLevel:0}/{xpNeeded:0}XP)"
            );
        }

        skillsText.text = sb.ToString();
    }
}
