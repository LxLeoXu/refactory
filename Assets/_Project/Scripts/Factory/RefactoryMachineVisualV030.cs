using UnityEngine;

// v0.3 Day 6: visual-only feedback. Never edits the machine inventory or production timer.
// Works with the existing FactoryMachine public IsProducing / IsReady properties.
[DisallowMultipleComponent]
public sealed class RefactoryMachineVisualV030 : MonoBehaviour
{
    [Header("Existing machine")]
    public FactoryMachine machine;

    [Header("New visual children")]
    public SpriteRenderer frame;
    public SpriteRenderer indicator;

    [Header("Style")]
    public Color accent = new Color(0.35f, 0.8f, 1f, 1f);
    [Min(0.1f)] public float pulseSpeed = 2.2f;
    [Range(0f, 1f)] public float frameOpacity = 0.45f;

    private void Awake()
    {
        if (machine == null) machine = GetComponent<FactoryMachine>();
    }

    readonly StatusStrip meter=new StatusStrip();
    ProductionStatus sampled;
    float sampleAt;
    private void LateUpdate()
    {
        if(!machine)return;
        if(Time.time>=sampleAt)
        {
            sampleAt=Time.time+.12f;
            sampled=machine.Status;
        }
        bool running=machine.IsProducing && !machine.PowerPaused;
        bool ready=machine.AvailableOutput>0;
        var activeColor=IndustrialTrim.Tint(sampled,ready);
        if(sampled==ProductionStatus.Manual && !ready)activeColor=accent;
        meter.Draw(transform,activeColor,machine.IsProducing?1-machine.SecondsLeft/machine.Duration:ready?1:.18f,running);
        float pulse=!running || PolishOptions.Reduced?.65f:.5f+.5f*Mathf.Sin(Time.time*pulseSpeed);
        if (frame != null)
        {
            Color color = activeColor;
            color.a = frameOpacity * (0.55f + 0.45f * pulse);
            frame.color = color;
        }
        if (indicator != null)
        {
            Color color = activeColor;
            color.a = 0.7f + 0.3f * pulse;
            indicator.color = color;
        }
    }
}
