using System;
using System.Collections.Generic;
using UnityEngine;

// Shared logical canvas prevents independently authored IMGUI panels colliding.
public static class RefactoryUILayout
{
    sealed class Modal
    {
        public MonoBehaviour owner;
        public Func<bool> open;
    }
    static readonly List<Modal> modals = new List<Modal>();
    public static int ResumeFrame=-1;
    public static float UserScale = 1f;
    public static float Scale => Mathf.Max(0.01f, Mathf.Min(Mathf.Clamp(UserScale, 0.75f, 2f), Screen.width / 1280f, Screen.height / 800f));
    public static float Width => Screen.width / Scale;
    public static float Height => Screen.height / Scale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { modals.Clear(); UserScale = 1f; }

    public static void RegisterModal(MonoBehaviour owner, Func<bool> open)
    {
        modals.RemoveAll(m => m.owner == null || m.owner == owner);
        modals.Add(new Modal { owner = owner, open = open });
    }

    public static MonoBehaviour CurrentPanel=>ActiveModal;
        static MonoBehaviour ActiveModal
    {
        get
        {
            foreach (var modal in modals)
                if (modal.owner != null && modal.owner.isActiveAndEnabled && modal.open())
                    return modal.owner;
            return null;
        }
    }

    // Pause runs after belts and automation, before ordinary modal Update methods.
    public static bool ModalHandlesEscape => ActiveModal is DungeonBiomes || ActiveModal is MachineUpgrades || ActiveModal is ResearchManager || ActiveModal is BaseStorageChest || ActiveModal is RefactoryStorageV030 ||
        ActiveModal is InnerSelfNPC || ActiveModal is RefactoryCraftingUIV030;

    public static bool CanDraw(MonoBehaviour owner)
    {
        if (Time.timeScale == 0f || Time.frameCount==ResumeFrame) return false;
        if (BaseConstruction.HandlesInput) return owner is BaseConstruction || owner is PlayerController;
        if (ConveyorSystem.HandlesInput && !(owner is ConveyorSystem) && !(owner is PlayerController)) return false;
        var modal = ActiveModal;
        if (owner is PlayerController && modal is RefactoryCraftingUIV030 craft &&
            !craft.lockPlayerControlsWhileOpen) return true;
        return modal == null || modal == owner;
    }

    public static Rect Centered(float width, float height) =>
        new Rect((Width - width) * 0.5f, (Height - height) * 0.5f, width, height);

    public static Scope Begin(MonoBehaviour owner) => new Scope(owner);

    public struct Scope : IDisposable
    {
        readonly GUISkin previousSkin;
        readonly Matrix4x4 matrix;
        readonly Color color;
        public Scope(MonoBehaviour owner)
        {
            matrix = GUI.matrix;
            previousSkin=GUI.skin;GUI.skin=PolishPanel.Skin;
            color = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            if (ActiveModal == owner)
            {
                GUI.color = new Color(0.025f, 0.035f, 0.05f, 0.92f);
                GUI.DrawTexture(new Rect(0, 0, Width, Height), Texture2D.whiteTexture);
                GUI.color = color;
            }
        }
        public void Dispose() { GUI.skin=previousSkin;GUI.matrix = matrix; GUI.color = color; }
    }
}
