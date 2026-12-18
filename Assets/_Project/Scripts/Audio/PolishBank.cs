using UnityEngine;
public enum SoundCue { Step, Dash, Attack, Damage, Heal, Eat, Pickup, Start, Complete, Belt, Generator, Shortage, Build, Upgrade, Research, Door, Alert, Defeat, Chest, Anomaly, Portal, Intro, Shift, Victory, Click, Open, Close, Success, Invalid, Energy, Menu, Base, Ruins, Crystal, Core }
public sealed class PolishBank : ScriptableObject
{
    public AudioClip[] clips;
    public bool Valid => clips!=null && clips.Length==(int)SoundCue.Core+1 && System.Array.TrueForAll(clips,c=>c);
    public AudioClip this[SoundCue id]=>clips[(int)id];
}
