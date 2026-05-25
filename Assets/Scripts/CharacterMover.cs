using UnityEngine;

public class CharacterMover : MonoBehaviour
{
    public float speed = 0.05f;
    private Animator animator;
    private PirateCoin targetCoin;
    private bool isCollecting = false;
    private float collectTimer = 0f;
    private float arrivalWaitTimer = 0f;
    private const float COLLECT_DURATION = 4.7f;
    private const float ARRIVAL_PAUSE = 0.5f;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (isCollecting)
        {
            collectTimer -= Time.deltaTime;

            if (targetCoin != null)
            {
                FaceTarget(targetCoin.transform.position);
            }

            if (targetCoin != null && collectTimer <= (COLLECT_DURATION - 1.0f))
            {
                Object.Destroy(targetCoin.gameObject);
                targetCoin = null;
            }

            if (collectTimer <= 0)
            {
                isCollecting = false;
                arrivalWaitTimer = 0;

                PirateCoin[] remainingCoins = Object.FindObjectsByType<PirateCoin>(FindObjectsSortMode.None);
                if (remainingCoins.Length == 0)
                {
                    Debug.Log("[CharacterMover] All coins collected! Victory!");
                    if (animator != null) animator.SetTrigger("Victory");
                }
            }
            if (animator != null) animator.SetBool("IsMoving", false);
            return;
        }

        bool isMoving = false;
        
        if (targetCoin == null)
        {
            FindNextCoin();
        }

        if (targetCoin != null)
        {
            isMoving = MoveToTarget(targetCoin.transform.position, 0.06f, true);
        }

        if (animator != null) animator.SetBool("IsMoving", isMoving);
    }

    void FindNextCoin()
    {
        PirateCoin[] coins = Object.FindObjectsByType<PirateCoin>(FindObjectsSortMode.None);
        if (coins.Length == 0) return;

        float minDistance = float.MaxValue;
        PirateCoin nearest = null;

        foreach (var coin in coins)
        {
            float dist = Vector3.Distance(transform.position, coin.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                nearest = coin;
            }
        }

        if (nearest != null)
        {
            targetCoin = nearest;
            arrivalWaitTimer = 0;
            Debug.Log($"[CharacterMover] New Target: Coin at {targetCoin.transform.position}");
        }
    }

    void FaceTarget(Vector3 targetPos)
    {
        Vector3 vectorToTarget = (targetPos - transform.position);
        vectorToTarget.y = 0;
        Vector3 direction = vectorToTarget.normalized;
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10f);
        }
    }

    bool MoveToTarget(Vector3 targetPos, float stopDistance, bool checkAce)
    {
        Vector3 currentPos = transform.position;
        Vector3 vectorToTarget = (targetPos - currentPos);
        vectorToTarget.y = 0;
        float distance = vectorToTarget.magnitude;

        FaceTarget(targetPos);

        if (distance < stopDistance) 
        {
            if (checkAce)
            {
                arrivalWaitTimer += Time.deltaTime;
                bool aceIsReady = CardTracker.Instance != null && CardTracker.Instance.IsAceTracked;

                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[CharacterMover] Waiting at Coin. Pause: {arrivalWaitTimer:F1}/0.5s. Ace Ready: {aceIsReady}");
                }

                if (arrivalWaitTimer >= ARRIVAL_PAUSE && aceIsReady)
                {
                    Debug.Log("[CharacterMover] Triggering pickup!");
                    if (animator != null) animator.SetTrigger("Take");
                    if (CardTracker.Instance != null) CardTracker.Instance.ConsumeAceDetection();
                    isCollecting = true;
                    collectTimer = COLLECT_DURATION;
                }
            }
            return false;
        }

        arrivalWaitTimer = 0;
        Vector3 direction = vectorToTarget.normalized;
        transform.position += direction * speed * Time.deltaTime;
        return true;
    }
}