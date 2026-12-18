using UnityEngine;
using UnityEngine.InputSystem;

// REFACTORY v0.3.0 - Camera Follow fix
// Keeps the public API used by Room, DungeonGenerator and other gameplay scripts.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Ciel")]
    public Transform target;
    [Min(0.01f)] public float smoothTime = 0.15f;
        [Range(0,1)]public float shakeScale=.75f;
    [Range(0,.05f)]public float dashShake=.012f;
    public bool alignToScreenPixels=true;

    [Header("Look ahead (mys)")]
    public bool useMouseLookAhead = true;
    [Range(0f, 1f)] public float lookAheadFactor = 0.25f;
    [Min(0f)] public float maxLookAhead = 3f;

    [Header("Hranice miestnosti / levelu")]
    public bool useBounds = false;
    public Vector2 minBounds = new Vector2(-20f, -20f);
    public Vector2 maxBounds = new Vector2(20f, 20f);

    [Header("Prechody Base <-> Dungeon")]
    [Tooltip("Ak chybaju referencie, kamera vyhlada objekt s tagom Player.")]
    public bool autoFindPlayer = true;
    [Tooltip("Po velkom presune hraca sa kamera okamzite presunie za nim.")]
    public bool snapAfterTeleport = true;
    [Min(1f)] public float teleportSnapDistance = 12f;
    [Tooltip("Ak hrac opusti hranice starej miestnosti, stare hranice sa odomknu. Nove nastavi Room.ApplyCameraBounds().")]
    public bool releaseStaleBounds = true;
    [Min(0f)] public float boundsExitTolerance = 0.5f;

    private Camera cam;
    private Vector3 smoothedPos;
    private Vector3 velocity;
    private float nextPlayerSearchTime;

    private float shakeTimer;
    private float shakeDuration;
    private float shakeMagnitude;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        smoothedPos = transform.position;
    }

    private void Start()
    {
        FindPlayerIfNeeded();
        if (target != null)
            SnapToTarget();
    }

    private void LateUpdate()
    {
        if(Time.timeScale<=0)return;
        if(!PolishOptions.Shake || PolishOptions.Reduced)shakeTimer=0;
        FindPlayerIfNeeded();
        if (target == null) return;

        // Hranice zo starej miestnosti alebo dungeonu nesmu udrzat kameru na mieste.
        if (useBounds && releaseStaleBounds && TargetOutsideCurrentBounds())
            ClearBounds();

        Vector2 desired = target.position;
        if (useMouseLookAhead && Mouse.current != null)
        {
            Vector3 screenPoint = Mouse.current.position.ReadValue();
            screenPoint.z = Mathf.Abs(target.position.z - transform.position.z);
            Vector2 mouseWorld = cam.ScreenToWorldPoint(screenPoint);
            Vector2 offset = (mouseWorld - (Vector2)target.position) * lookAheadFactor;
            desired += Vector2.ClampMagnitude(offset, maxLookAhead);
        }

        Vector3 wanted = new Vector3(desired.x, desired.y, smoothedPos.z);
        if (useBounds)
            wanted = ClampToBounds(wanted);

        // Pri teleportacii nevytvarame dlhy prelet kamery cez mapu.
        if (snapAfterTeleport &&
            Vector2.Distance(smoothedPos, (Vector2)target.position) > teleportSnapDistance)
        {
            smoothedPos = wanted;
            velocity = Vector3.zero;
        }
        else
        {
            smoothedPos = Vector3.SmoothDamp(
                smoothedPos, wanted, ref velocity, Mathf.Max(0.01f, smoothTime*2*PolishOptions.Level[5]));
        }

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeTimer / Mathf.Max(0.001f, shakeDuration));
            shakeOffset = (Vector3)(new Vector2(Mathf.Sin(Time.time*97),Mathf.Cos(Time.time*83)) * shakeScale * shakeMagnitude * fade);
        }

        Vector3 output=smoothedPos+shakeOffset;
        if(alignToScreenPixels && cam.orthographic && cam.pixelHeight>0)
        {
            float pitch=cam.orthographicSize*2/cam.pixelHeight;
            output.x=Mathf.Round(output.x/pitch)*pitch;
            output.y=Mathf.Round(output.y/pitch)*pitch;
        }
        transform.position=useBounds?ClampToBounds(output):output;
    }

    private void FindPlayerIfNeeded()
    {
        if (target != null || !autoFindPlayer || Time.unscaledTime < nextPlayerSearchTime)
            return;

        nextPlayerSearchTime = Time.unscaledTime + 1f;
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            target = player.transform;
    }

    private bool TargetOutsideCurrentBounds()
    {
        Vector2 point = target.position;
        return point.x < minBounds.x - boundsExitTolerance ||
               point.x > maxBounds.x + boundsExitTolerance ||
               point.y < minBounds.y - boundsExitTolerance ||
               point.y > maxBounds.y + boundsExitTolerance;
    }

    private Vector3 ClampToBounds(Vector3 pos)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float minX = minBounds.x + halfW;
        float maxX = maxBounds.x - halfW;
        float minY = minBounds.y + halfH;
        float maxY = maxBounds.y - halfH;

        pos.x = minX > maxX ? (minBounds.x + maxBounds.x) * 0.5f : Mathf.Clamp(pos.x, minX, maxX);
        pos.y = minY > maxY ? (minBounds.y + maxBounds.y) * 0.5f : Mathf.Clamp(pos.y, minY, maxY);
        return pos;
    }

    // API pouzivane existujucimi Room/Dungeon skriptmi.
    public void SetBounds(Vector2 min, Vector2 max)
    {
        minBounds = Vector2.Min(min, max);
        maxBounds = Vector2.Max(min, max);
        useBounds = true;
    }

    // Zavolaj po navrate na base, ak tam nechces zamknutie na dungeonovu miestnost.
    public void ClearBounds()
    {
        useBounds = false;
    }

    // Volitelne zavolanie po teleporte hraca cez gate alebo return portal.
    public void SnapToTarget()
    {
        FindPlayerIfNeeded();
        if (target == null) return;

        Vector3 wanted = new Vector3(target.position.x, target.position.y, transform.position.z);
        if (useBounds && releaseStaleBounds && TargetOutsideCurrentBounds())
            ClearBounds();
        if (useBounds)
            wanted = ClampToBounds(wanted);

        smoothedPos = wanted;
        velocity = Vector3.zero;
        transform.position = smoothedPos;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        SnapToTarget();
    }

    // API pre enemy damage / attack efekty.
    public void Shake(float duration, float magnitude)
    {
        if(!PolishOptions.Shake || PolishOptions.Reduced)return;
        shakeDuration = Mathf.Max(0.001f, duration);
        shakeTimer = shakeDuration;
        shakeMagnitude = Mathf.Max(0f, magnitude);
    }

    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.yellow;
        Vector2 center = (minBounds + maxBounds) * 0.5f;
        Vector2 size = maxBounds - minBounds;
        Gizmos.DrawWireCube(center, size);
    }
}
