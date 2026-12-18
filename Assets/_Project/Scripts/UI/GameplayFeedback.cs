using System.Collections.Generic;
using UnityEngine;

public static class GameplayFeedback
{
    public struct Notice { public string text; public float until; }
    static readonly List<Notice> notices = new List<Notice>();
    public static IReadOnlyList<Notice> Notices => notices;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { notices.Clear(); }
    public static void Show(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        text = Loc.T(text);
        if (notices.Count>0 && notices[notices.Count-1].text==text && notices[notices.Count-1].until>Time.unscaledTime) return;
        notices.Add(new Notice { text=text, until=Time.unscaledTime+3.5f });
        while(notices.Count>3)notices.RemoveAt(0);
    }
}
