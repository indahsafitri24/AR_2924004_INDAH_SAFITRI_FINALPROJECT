using UnityEngine;

public class ARObjectController : MonoBehaviour
{
    [Header("Target AR")]
    public Transform targetObject;
    public string targetTag = "ARObject";

    [Header("Rotation")]
    public float rotateStep = 15f;
    [Tooltip("Putar child pertama (model) agar tidak tertimpa tracking pada root.")]
    public bool rotateChild = true;

    [Header("Scale (relatif terhadap ukuran awal)")]
    public float scaleFactor = 1.15f;
    public float minScale = 0.2f;   // 0.2x ukuran awal
    public float maxScale = 2.0f;   // 2x ukuran awal

    [Header("Feedback Audio")]
    public AudioSource audioSource;
    [Tooltip("Klip per tombol. Jika kosong, memakai klip bawaan AudioSource.")]
    public AudioClip rotateClip;
    public AudioClip scaleUpClip;
    public AudioClip scaleDownClip;

    [Header("Feedback Visual (opsional)")]
    [Tooltip("Model akan 'berdenyut' sebentar saat interaksi berhasil.")]
    public bool visualPulse = true;
    public float pulseAmount = 1.06f;
    public float pulseDuration = 0.12f;

    private Transform scaleOwner;
    private Vector3 initialScale = Vector3.one;
    private float pulseTimer = -1f;
    private Transform pulseTarget;
    private Vector3 pulseBaseScale;

    void Start()
    {
        FindTargetIfNeeded();
    }

    public void FindTargetIfNeeded()
    {
        if (targetObject != null) return;

        GameObject found = GameObject.FindGameObjectWithTag(targetTag);
        if (found != null)
        {
            targetObject = found.transform;
        }
    }

    private bool TargetReady()
    {
        if (targetObject == null)
        {
            FindTargetIfNeeded();
        }

        if (targetObject == null)
        {
            Debug.Log("Target AR belum ada. Scan marker terlebih dahulu.");
            return false;
        }

        // Marker sedang Lost -> model nonaktif, abaikan tombol
        if (!targetObject.gameObject.activeInHierarchy)
        {
            Debug.Log("Marker sedang tidak terlacak. Arahkan kamera ke marker.");
            return false;
        }

        return true;
    }

    private Transform GetRotateTarget()
    {
        if (rotateChild && targetObject.childCount > 0)
        {
            return targetObject.GetChild(0);
        }
        return targetObject;
    }

    public void RotateLeft()
    {
        if (!TargetReady()) return;
        GetRotateTarget().Rotate(0f, -rotateStep, 0f, Space.Self);
        PlayFeedback(rotateClip);
    }

    public void RotateRight()
    {
        if (!TargetReady()) return;
        GetRotateTarget().Rotate(0f, rotateStep, 0f, Space.Self);
        PlayFeedback(rotateClip);
    }

    public void ScaleUp()
    {
        if (!TargetReady()) return;
        ApplyScale(scaleFactor);
        PlayFeedback(scaleUpClip);
    }

    public void ScaleDown()
    {
        if (!TargetReady()) return;
        ApplyScale(1f / scaleFactor);
        PlayFeedback(scaleDownClip);
    }

    private void ApplyScale(float factor)
    {
        if (scaleOwner != targetObject)
        {
            scaleOwner = targetObject;
            initialScale = targetObject.localScale;

            if (initialScale.x < 0.0001f)
            {
                initialScale = Vector3.one * 0.0001f;
            }
        }

        float currentRatio = targetObject.localScale.x / initialScale.x;
        float desiredRatio = Mathf.Clamp(currentRatio * factor, minScale, maxScale);

        targetObject.localScale = initialScale * desiredRatio;
    }

    private void PlayFeedback(AudioClip clip)
    {
        if (audioSource != null)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
            else audioSource.Play();
        }

        if (visualPulse && targetObject != null)
        {
            StartPulse();
        }
    }

    private void StartPulse()
    {
        Transform t = GetRotateTarget();
        if (pulseTimer >= 0f && pulseTarget != null)
        {
            pulseTarget.localScale = pulseBaseScale; // reset pulse sebelumnya
        }
        pulseTarget = t;
        pulseBaseScale = t.localScale;
        pulseTimer = 0f;
    }

    void Update()
    {
        if (pulseTimer < 0f) return;

        if (pulseTarget == null)
        {
            pulseTimer = -1f;
            return;
        }

        pulseTimer += Time.deltaTime;
        float k = Mathf.Clamp01(pulseTimer / pulseDuration);
        float s = 1f + (pulseAmount - 1f) * Mathf.Sin(k * Mathf.PI);
        pulseTarget.localScale = pulseBaseScale * s;

        if (k >= 1f)
        {
            pulseTarget.localScale = pulseBaseScale;
            pulseTimer = -1f;
        }
    }
}
