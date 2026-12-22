using JetBrains.Annotations;
using System.Collections;
using System.Runtime.CompilerServices;
using TMPro;
using Unity.Properties;
using Unity.VisualScripting;
using UnityEditor.Experimental;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class PlayerScript : MonoBehaviour
{

    [Header("References")]
    [SerializeField] InputActionAsset InputActions;
    [SerializeField] DialogueUI dialogueUI;
    private PlayerScript playerScript;
    private Rigidbody2D rb;
    private Animator animator;
    private PlayerAttackScript playerCombatScript;
    private PlayerHealthScript playerHealthScript;
    private playerDefenceScript playerDefenceScript;
    public SpriteRenderer spriteRenderer;

    [Header("Jump Settings")]
    [SerializeField] float jumpForce;
    [SerializeField] float fallMultipierSlow;
    [SerializeField] float fallMultipierFast;
    [SerializeField] float timerJumpLimit;

    private bool canJump;
    private bool isJumping;
    private float timerJump = 0f;
    private bool isJumpCompleted;
    private bool justJumped;

    [Header("Coyote Time")]
    [SerializeField] float timerCoyoteTimeLimit;

    private float timerCoyoteTime;

    [Header("Jump Buffer")]
    [SerializeField] float timerJumpBufferLimit;

    private float timerJumpBuffer;

    [Header("Vault")]
    [SerializeField] float topRayShiftAmount;
    [SerializeField] float bottomRayShiftAmount;
    [SerializeField] float vaultRayLength;
    [SerializeField] float vaultUpSpeed;
    [SerializeField] float vaultOverSpeed;
    [SerializeField] float playerHeight;
    [SerializeField] float vaultOverDistance;
    public bool isVaulting;
    private Vector2 targetDestination;


    [Header("IsGrounded")]
    [SerializeField] float rayCastLength;
    [SerializeField] float rayShiftLeftAmount;
    [SerializeField] float rayShiftRightAmount;

    private bool isGrounded;
    public bool IsGrounded => isGrounded;

    [Header("Player movement and input")]
    [SerializeField] float walkSpeed;
    [SerializeField] float sprintSpeed;
    [SerializeField] float decelRate;
    [SerializeField] float focusedSpeed;
    [SerializeField] float airControl;
    float targetSpeed = 0f;

    private bool isSliding;
    private bool isMoving;
    private bool isFalling;
    private bool isMovingRight;
    private bool isMovingLeft;
    private bool isSprinting;

    private InputAction jumpAction;
    private InputAction attackAction;
    private InputAction sprintAction;
    private InputAction moveAction;
    private InputAction LB;
    private InputAction interactAction;

    [Header("Public references")]

    [Header("Player Animator")]


    [Header("Extras")]
    private Vector2 velocity;
    public Vector2 moveDirection;
    public float horizontal;
    public bool isOnEnemy;
    public float scale;

    public DialogueUI DialogueUI => dialogueUI;

    public IInteractable Interactable { get; set; }



    private void Awake()
    {
        playerScript = GetComponent<PlayerScript>();
        playerCombatScript = GetComponent<PlayerAttackScript>();
        playerHealthScript = GetComponent<PlayerHealthScript>();
        playerCombatScript = GetComponent<PlayerAttackScript>();
        playerDefenceScript = GetComponent<playerDefenceScript>();

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        jumpAction = InputSystem.actions.FindAction("Jump");
        attackAction = InputSystem.actions.FindAction("Attack");
        sprintAction = InputSystem.actions.FindAction("Sprint");
        moveAction = InputSystem.actions.FindAction("Move");
        LB = InputSystem.actions.FindAction("LB");
        interactAction = InputSystem.actions.FindAction("Focus");

    }

    void Start()
    {
        InputActions.FindActionMap("UI").Disable();
        InputActions.FindActionMap("Gameplay").Enable();

        timerJumpBuffer = timerJumpBufferLimit;
    }

    private void OnEnable()
    {
        InputActions.FindActionMap("Gameplay").Enable();
    }

    private void OnDisable()
    {
        InputActions.FindActionMap("Gameplay").Disable();
    }

    void Update()
    {       
        if (dialogueUI.isOpen)
        {
            moveDirection = Vector2.zero;
            updateAnimations();
            return;
        }

        if (isVaulting) return;

        moveDirection = moveAction.ReadValue<Vector2>();
        horizontal = moveDirection.x;
        scale = transform.localScale.x;

        // Movement
        if (!LB.IsPressed())
        {      
            jump();
        }
        capVelocity();
        checkIsGrounded();
        coyoteTime();
        jumpBuffer();
        vault();

        // Animations
        updateAnimations();

        if (interactAction.WasPressedThisFrame() && !LB.IsPressed() && Mathf.Abs(rb.linearVelocity.x) < 0.1f)
        {
            if (Interactable != null)
            {
                Interactable.Interact(this);
            }
        }
    }

    void FixedUpdate()
    {
        if (isVaulting) return;

        if (isSliding)
        {
            rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, decelRate * Time.fixedDeltaTime);
            animator.Play("Stop Sprinting Slide");

            if (Mathf.Abs(rb.linearVelocity.x) < 1.4f)
            {

                rb.linearVelocity = Vector2.zero;
                isSliding = false;
            }
        }
        else
        {
            velocity = rb.linearVelocity;
            movePlayer();
            rb.linearVelocity = velocity;
        }
    }

    void movePlayer()
    {
        float absScale = Mathf.Abs(transform.localScale.x);

        // Check player movement input
        if (moveDirection.x > 0.4 && !playerHealthScript.isKnockedBack && !playerCombatScript.isLunging)
        {
            isMovingRight = true;
        }
        else
        {
            isMovingRight = false;
        }

        if (moveDirection.x < -0.4 && !playerHealthScript.isKnockedBack && !playerCombatScript.isLunging)
        {
            isMovingLeft = true;
        }
        else
        {
            isMovingLeft = false;
        }

        if (!isMovingLeft && !isMovingRight && isGrounded)
        {
            targetSpeed = 0f;
        }

        if (playerCombatScript.isAttacking && !isGrounded)
        {
            targetSpeed = velocity.x;
        }

        if (isMovingRight)
        {
            if (sprintAction.IsPressed() && !playerCombatScript.isAttacking)
            {
                targetSpeed = sprintSpeed;
                isSprinting = true;
            }
            else if (!sprintAction.IsPressed() && !playerCombatScript.isAttacking)
            {
                targetSpeed = walkSpeed;
                isSprinting = false;
            }
            else if (playerCombatScript.isAttacking && !playerCombatScript.isLunging &&isGrounded)
            {
                targetSpeed = 0f;
                isSprinting = false;
            }
        }
        else if (isMovingLeft)
        {
            if (sprintAction.IsPressed() && !playerCombatScript.isAttacking)
            {
                targetSpeed = -sprintSpeed;
                isSprinting = true;
            }
            else if (!sprintAction.IsPressed() && !playerCombatScript.isAttacking)
            {
                targetSpeed = -walkSpeed;
                isSprinting = false;
            }
            else if (playerCombatScript.isAttacking && !playerCombatScript.isLunging &&isGrounded)
            {
                targetSpeed = 0f;
                isSprinting = false;
            }
        }

        if (!playerCombatScript.isLunging && !playerHealthScript.isKnockedBack)
        {
            if (isGrounded)
            {
                velocity.x = targetSpeed;
            }
            else
            {
                velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, airControl * Time.fixedDeltaTime);
            }
        }

        if (isMovingRight && !playerCombatScript.isAttacking && !playerDefenceScript.IsParrying && !playerDefenceScript.justFinishedParry)
        {
            transform.localScale = new Vector3(absScale, absScale, absScale);
        }

        if (isMovingLeft && !playerCombatScript.isAttacking && !playerDefenceScript.IsParrying && !playerDefenceScript.justFinishedParry)
        {
            transform.localScale = new Vector3(-absScale, absScale, absScale);
        }

        if (!isMovingLeft && !isMovingRight && !playerHealthScript.isKnockedBack && !isOnEnemy && !playerCombatScript.isAttacking && !playerCombatScript.isLunging)
        {
            velocity.x = 0;
        }

        // Make jumps fast and falling slow
        if (rb.linearVelocity.y < 0f)
        {
            rb.gravityScale = fallMultipierSlow;
        }
        else
        {
            rb.gravityScale = fallMultipierFast;
        }   
    }

    void capVelocity()
    {
        if (rb.linearVelocity.y < -10f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -10f);
        }
    }

    void checkIsGrounded()
    {
        Vector2 leftRayPosition = (Vector2)transform.position + Vector2.left * rayShiftLeftAmount;
        Vector2 rightRayPosition = (Vector2)transform.position + Vector2.right * rayShiftRightAmount;

        int layerMask = LayerMask.GetMask("Ground", "Hurtbox");

        RaycastHit2D middleHit = Physics2D.Raycast(transform.position, Vector2.down, rayCastLength, layerMask);
        RaycastHit2D leftHit = Physics2D.Raycast(leftRayPosition, Vector2.down, rayCastLength, layerMask);
        RaycastHit2D rightHit = Physics2D.Raycast(rightRayPosition, Vector2.down, rayCastLength, layerMask);

        Debug.DrawRay(transform.position, Vector2.down * rayCastLength, Color.orange);
        Debug.DrawRay(leftRayPosition, Vector2.down * rayCastLength, Color.red);
        Debug.DrawRay(rightRayPosition, Vector2.down * rayCastLength, Color.yellow);

        isGrounded = (middleHit.collider != null && middleHit.collider.CompareTag("Jumpable")) ||
                     (leftHit.collider != null && leftHit.collider.CompareTag("Jumpable")) ||
                     (rightHit.collider != null && rightHit.collider.CompareTag("Jumpable"));

        // if on a Hurtbox, move with it
        isOnEnemy = (middleHit.collider != null && middleHit.collider.gameObject.layer == LayerMask.NameToLayer("Hurtbox"));

        if (isOnEnemy)
        {
            //Debug.Log("Is on enemy: " + isOnEnemy + ". Collider is: " + middleHit.collider.name);
            Rigidbody2D onEnemyRb = middleHit.collider.GetComponent<Rigidbody2D>();

            if (onEnemyRb != null && !isMovingLeft && !isMovingRight)
            {
                rb.linearVelocity = new Vector2(onEnemyRb.linearVelocity.x, rb.linearVelocity.y);
            }
        }
    }

    void jump()
    {
        // Check if able to jump
        if (isGrounded && !isJumpCompleted &&
            timerJump < timerJumpLimit && timerCoyoteTime < timerCoyoteTimeLimit && !playerCombatScript.isAttacking)
        {
            canJump = true;
        }
        else if (timerJump >= timerJumpLimit || (!isGrounded && timerCoyoteTime >= timerCoyoteTimeLimit && !isJumping))
        {
            canJump = false;
        }

        // Check if jumping
        if (canJump && jumpAction.IsPressed())
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            timerJump += Time.deltaTime;
        }
        
        // Check is the player is jumping
        if (jumpAction.IsPressed() && (rb.linearVelocity.y > 0 || timerCoyoteTime < timerCoyoteTimeLimit) && !playerCombatScript.isAttacking)
        {
            isJumping = true;
        }
        else
        {
            isJumping = false;
        }

        //check is jump gets interupted
        if (jumpAction.WasReleasedThisFrame())
        {
            if (velocity.y > 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                isJumpCompleted = true;
            }
            else
            {
                isJumpCompleted = true;
            }
        }

        //Check if reached max jump height
        if (timerJump >= timerJumpLimit)
        {
            isJumpCompleted = true;
        }



        // Reset bools if grounded
        if (isGrounded && !jumpAction.IsPressed() || isGrounded && timerJumpBuffer < timerJumpBufferLimit)
        {
            isJumpCompleted = false;
            timerJump = 0;
            timerCoyoteTime = 0;
        }

    }

    void coyoteTime()
    {
        if (!isGrounded && timerCoyoteTime < timerCoyoteTimeLimit && !isJumping && !isJumpCompleted)
        {
            timerCoyoteTime += Time.deltaTime;
        }
        else if (isJumpCompleted)
        {
            timerCoyoteTime = timerCoyoteTimeLimit;
        }
    }

    void jumpBuffer()
    {
        if (jumpAction.WasPressedThisFrame())
        {
            timerJumpBuffer = 0;
        }

        if (jumpAction.IsPressed() && !isJumping)
        {

            timerJumpBuffer += Time.deltaTime;
        }
        else
        {
            timerJumpBuffer = timerJumpBufferLimit;
        }

    }

    public void FaceTowards(Transform TargetTransform)
    {
        float absScale = Mathf.Abs(transform.localScale.x);

        if (TargetTransform.position.x > transform.position.x)
        {
            transform.localScale = new Vector3(absScale, absScale, absScale);
        }
        else
        {
            transform.localScale = new Vector3(-absScale, absScale, absScale);
        }
    }

    void vault()
    {
        Vector2 topVaultRayPosition = (Vector2)transform.position + Vector2.up * topRayShiftAmount;
        Vector2 bottomVaultRayPosition = (Vector2)transform.position + Vector2.down * bottomRayShiftAmount;

        int layerMask = LayerMask.GetMask("Ground");

        RaycastHit2D topVaultRay = Physics2D.Raycast(topVaultRayPosition, Vector2.right * scale, vaultRayLength, layerMask);
        RaycastHit2D bottomVaultRay = Physics2D.Raycast(bottomVaultRayPosition, Vector2.right * scale, vaultRayLength, layerMask );

        Debug.DrawRay(topVaultRayPosition, Vector2.right * vaultRayLength * scale, Color.green);
        Debug.DrawRay(bottomVaultRayPosition, Vector2.right * vaultRayLength * scale, Color.green);

        if (topVaultRay.collider == null && bottomVaultRay.collider != null && jumpAction.IsPressed() && !isGrounded && isVaulting == false)
        {
            isVaulting = true;
            animator.SetTrigger("Vault");
            InputActions.FindActionMap("Gameplay").Disable();

            Vector2 aboveLedgePosition = new Vector2(bottomVaultRay.point.x + (scale * 0.5f), topVaultRayPosition.y);
            RaycastHit2D ledgeTopRay = Physics2D.Raycast(aboveLedgePosition, Vector2.down, 2f, layerMask);
            Debug.DrawRay(aboveLedgePosition, Vector2.down * 2f, Color.green);

            targetDestination = new Vector2(bottomVaultRay.point.x + (scale * vaultOverDistance), ledgeTopRay.point.y + playerHeight);

            StartCoroutine(VaultMovement());
        }
    }

    IEnumerator VaultMovement()
    {
        Vector2 upTarget;
        Vector2 overTarget;

        upTarget = new Vector2(transform.position.x, targetDestination.y);
        overTarget = new Vector2(targetDestination.x, targetDestination.y);

        while (Vector2.Distance(transform.position, upTarget) > 0.2f)
        {
            transform.position = Vector2.MoveTowards(transform.position, upTarget, vaultUpSpeed * Time.deltaTime);
            yield return null;
        }

        while    (Vector2.Distance(transform.position, overTarget) > 0.2f)
        {
            transform.position = Vector2.MoveTowards(transform.position, overTarget, vaultOverSpeed * Time.deltaTime);
            yield return null;
        }
    }

    public void OnVaultEnd()
    {
        isVaulting = false;
        InputActions.FindActionMap("Gameplay").Enable();
    }

    void updateAnimations()
    {
        float horizontal = moveDirection.x;

        if (Mathf.Abs(horizontal) > 0.4f)
        {
            isMoving = true;
        }
        else
        {
            isMoving = false;
        }


        if (!isGrounded && velocity.y < 0 && !isVaulting)
        {
            isFalling = true;
        }
        else
        {
            isFalling = false;
        }

        // Check if player just stopped moving while at running
        if (moveAction.WasReleasedThisFrame() && Mathf.Abs(velocity.x) > walkSpeed && isGrounded && !playerCombatScript.isAttacking)
        {
            isSliding = true;
        }

        animator.SetBool("isJumping", isJumping);
        animator.SetBool("isMoving", isMoving);
        animator.SetBool("isFalling", isFalling);
        animator.SetBool("isAttacking", playerCombatScript.isAttacking);
        animator.SetBool("isSprinting", isSprinting);
        animator.SetBool("isGrounded", isGrounded);
        animator.SetBool("isParrying", playerDefenceScript.IsParrying);
    }
    
    public void onIdleCompleted()
    {
        if (Random.Range(0, 40) == 1)
        {
            animator.Play("Sword Slip");
        }
    }

    public void onStopSprintingSlide()
    {
        animator.Play("Idle");
    }
}

