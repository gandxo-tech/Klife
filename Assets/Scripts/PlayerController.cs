using UnityEngine;

/// <summary>
/// Pilote le joueur : 3 couloirs, saut, glissement au doigt (mobile) ou au clavier (éditeur).
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Déplacement")]
    public float laneDistance = 2.4f;
    public float laneChangeSpeed = 14f;
    public float jumpForce = 9.5f;
    public float gravity = -26f;
    public float groundY = 1f; // centre de la capsule posée au sol

    private int lane;             // 0 = gauche, 1 = centre, 2 = droite
    private float targetX;
    private float height;         // hauteur au-dessus du sol
    private float verticalSpeed;
    private bool grounded = true;
    private bool alive = true;

    private Vector2 touchStart;
    private bool tracking = false;
    private const float SwipeThreshold = 35f;

    // Boîte de collision du joueur (un peu plus petite que la capsule pour être indulgent)
    private static readonly Vector3 HalfExtents = new Vector3(0.42f, 1f, 0.42f);

    public bool IsAlive => alive;

    void Start()
    {
        lane = 1;
        targetX = 0f;
        height = 0f;
    }

    void Update()
    {
        if (!alive) return;

        HandleKeyboard();
        HandleTouch();
        ApplyMovement();
        CheckCollisions();
    }

    private void CheckCollisions()
    {
        Vector3 center = transform.position;

        for (int i = Obstacle.Active.Count - 1; i >= 0; i--)
        {
            Obstacle obstacle = Obstacle.Active[i];
            if (obstacle == null) continue;

            if (obstacle.Overlaps(center, HalfExtents))
            {
                Die();
                return;
            }
        }
    }

    private void Die()
    {
        if (!alive) return;
        alive = false;
        GameManager.Instance?.GameOver();
    }

    private void HandleKeyboard()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q))
            ChangeLane(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            ChangeLane(1);
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) ||
            Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.W))
            Jump();
    }

    private void HandleTouch()
    {
        if (Input.touchCount == 0) return;

        Touch touch = Input.GetTouch(0);

        if (touch.phase == TouchPhase.Began)
        {
            touchStart = touch.position;
            tracking = true;
        }
        else if (tracking && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Ended))
        {
            Vector2 delta = touch.position - touchStart;

            if (Mathf.Abs(delta.x) > SwipeThreshold && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                ChangeLane(delta.x > 0f ? 1 : -1);
                tracking = false;
            }
            else if (delta.y > SwipeThreshold && Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
            {
                Jump();
                tracking = false;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                // Un simple appui fait sauter le joueur.
                if (Mathf.Abs(delta.x) < SwipeThreshold && Mathf.Abs(delta.y) < SwipeThreshold)
                    Jump();
                tracking = false;
            }
        }
    }

    private void ApplyMovement()
    {
        // Couloirs
        targetX = (lane - 1) * laneDistance;
        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(position.x, targetX, laneChangeSpeed * Time.deltaTime);

        // Saut
        if (!grounded)
        {
            verticalSpeed += gravity * Time.deltaTime;
            height += verticalSpeed * Time.deltaTime;

            if (height <= 0f)
            {
                height = 0f;
                verticalSpeed = 0f;
                grounded = true;
            }
        }

        position.y = groundY + height;
        transform.position = position;
    }

    public void ChangeLane(int direction)
    {
        lane = Mathf.Clamp(lane + direction, 0, 2);
    }

    public void Jump()
    {
        if (!grounded || !alive) return;
        verticalSpeed = jumpForce;
        grounded = false;
    }

    public void Kill()
    {
        alive = false;
    }
}
