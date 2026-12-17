using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum WinRule { ReachGoal, CollectAllAndDefeatAll }

/// <summary>Scene rules: win / game over, restart, and the on-screen HUD (hearts, fruit, enemies).</summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    /// <summary>True once the level is won or lost: players stop reading input.</summary>
    public static bool InputLocked => Instance != null && (Instance.won || Instance.lost);

    public string levelTitle = "Level";
    public WinRule winRule = WinRule.ReachGoal;
    public Health player;
    [Tooltip("The player dies if it falls below this height.")]
    public float killY = -4f;
    public Texture2D heartFull;
    public Texture2D heartEmpty;
    [TextArea] public string controlsHint = "Move: A/D   Jump: Space";

    int fruitTotal, fruitCollected, enemyTotal, enemiesDefeated;
    bool won, lost;
    float endTime;
    GUIStyle textStyle, bigStyle;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        fruitTotal = FindObjectsByType<Collectible>().Length;
        foreach (var e in FindObjectsByType<EnemyBrain>())
        {
            Health h = e.GetComponent<Health>();
            if (h == null) continue;
            enemyTotal++;
            h.Died += _ => EnemyDefeated();
        }
        if (player != null) player.Died += _ => Lose();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.rKey.wasPressedThisFrame) Restart();
            if (kb.escapeKey.wasPressedThisFrame) Application.Quit();
        }

        if (!won && !lost && player != null && player.transform.position.y < killY)
            player.Kill();
    }

    public void FruitCollected()
    {
        fruitCollected++;
        CheckWin();
    }

    void EnemyDefeated()
    {
        enemiesDefeated++;
        CheckWin();
    }

    void CheckWin()
    {
        if (winRule == WinRule.CollectAllAndDefeatAll &&
            fruitCollected >= fruitTotal && enemiesDefeated >= enemyTotal)
            Win();
    }

    public void Win()
    {
        if (won || lost) return;
        won = true;
        endTime = Time.time;
        SoundBank.StopMusic();
        SoundBank.Play(Sfx.Win);
    }

    void Lose()
    {
        if (won || lost) return;
        lost = true;
        endTime = Time.time;
        SoundBank.StopMusic();
    }

    public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    // ---------------- HUD ----------------
    void OnGUI()
    {
        float s = Screen.height / 360f;
        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            bigStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter };
        }
        textStyle.fontSize = Mathf.RoundToInt(11 * s);
        bigStyle.fontSize = Mathf.RoundToInt(28 * s);

        // hearts
        if (player != null && heartFull != null)
        {
            float size = 13 * s;
            for (int i = 0; i < player.maxHealth; i++)
            {
                Texture2D tex = i < player.Current ? heartFull : (heartEmpty != null ? heartEmpty : heartFull);
                GUI.DrawTexture(new Rect(8 * s + i * (size + 3 * s), 8 * s, size, size * 12f / 13f), tex);
            }
        }

        string info = $"Fruit {fruitCollected}/{fruitTotal}";
        if (enemyTotal > 0) info += $"     Enemies {enemiesDefeated}/{enemyTotal}";
        Shadow(new Rect(8 * s, 24 * s, 400 * s, 20 * s), info, textStyle);
        Shadow(new Rect(8 * s, Screen.height - 22 * s, Screen.width, 20 * s), controlsHint + "    R: restart   Esc: quit", textStyle);

        if (won || lost)
        {
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            string title = won ? $"{levelTitle} complete!" : "Game Over";
            Shadow(new Rect(0, Screen.height * 0.5f - 40 * s, Screen.width, 40 * s), title, bigStyle);
            bigStyle.fontSize = Mathf.RoundToInt(12 * s);
            Shadow(new Rect(0, Screen.height * 0.5f + 4 * s, Screen.width, 20 * s),
                   $"Fruit {fruitCollected}/{fruitTotal}  -  press R to play again", bigStyle);
        }
    }

    static void Shadow(Rect r, string text, GUIStyle style)
    {
        Color c = style.normal.textColor;
        style.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
        style.normal.textColor = c;
    }
}
