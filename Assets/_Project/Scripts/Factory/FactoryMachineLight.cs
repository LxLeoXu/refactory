using UnityEngine;

// Farba kontrolky: cervena = caka, oranzova = vyraba, zelena = hotovo.
[RequireComponent(typeof(FactoryMachine))]
public class FactoryMachineLight : MonoBehaviour
{
    public SpriteRenderer statusLamp;
    FactoryMachine machine;
    void Awake() { machine = GetComponent<FactoryMachine>(); }
    void Update()
    {
        if (statusLamp == null) return;
        statusLamp.color=IndustrialTrim.Tint(machine.Status,machine.AvailableOutput>0);
    }
}
