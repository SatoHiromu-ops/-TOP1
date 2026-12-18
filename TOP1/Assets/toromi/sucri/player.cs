using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class player : MonoBehaviour
{
    public float speed = 5f;
    public float rotationSpeed = 10f;

    private Rigidbody rb;
    private Transform cameraTransform;

    [Header("ダッシュ設定")]
    public float dashSpeed = 10f;

    [Header("スタミナ設定")]
    public float maxStamina = 100f;
    public float stamina = 100f;
    public float staminaUseRate = 25f;
    public float staminaRecoveryRate = 15f;

    [Header("スタミナゲージ")]
    public Slider staminaSlider;

    [Header("アイテム取得")]
    public float pickupDistance = 5f;
    private Item currentLookItem;

    [Header("懐中電灯")]
    public GameObject flashlight;
    public Transform holdPoint;

    [Header("Playerの光源")]
    public Light playerLight;

    private bool flashlightIsHeld = false;
    private bool flashlightIsOn = false;

    // ポーズ中の操作停止
    private bool isPaused = false;

    // 倒された(消された)後の二重処理防止
    private bool isDead = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        cameraTransform = Camera.main.transform;

        flashlight.SetActive(false);

        if (playerLight != null)
        {
            playerLight.enabled = false;
            playerLight.transform.SetParent(cameraTransform, false);
            playerLight.transform.localPosition =
                new Vector3(0f, 0f, 0.3f);
            playerLight.transform.localRotation =
                Quaternion.identity;
        }

        flashlightIsOn = false;

        stamina = maxStamina;

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = stamina;
        }
    }

    void FixedUpdate()
    {
        if (isDead || isPaused || Time.timeScale == 0f)
            return;

        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed)
                input.x -= 1f;

            if (Keyboard.current.dKey.isPressed)
                input.x += 1f;

            if (Keyboard.current.sKey.isPressed)
                input.y -= 1f;

            if (Keyboard.current.wKey.isPressed)
                input.y += 1f;
        }

        // ダッシュ判定
        bool isDashing =
            Keyboard.current != null &&
            Keyboard.current.leftShiftKey.isPressed &&
            stamina > 0f &&
            input.sqrMagnitude > 0.01f;

        float currentSpeed = speed;

        if (isDashing)
        {
            currentSpeed = dashSpeed;

            stamina -= staminaUseRate * Time.fixedDeltaTime;

            if (stamina <= 0f)
            {
                stamina = 0f;
                currentSpeed = speed;
            }
        }
        else
        {
            stamina += staminaRecoveryRate * Time.fixedDeltaTime;
        }

        stamina = Mathf.Clamp(stamina, 0f, maxStamina);

        if (staminaSlider != null)
        {
            staminaSlider.value = stamina;
        }

        if (input.sqrMagnitude < 0.01f)
            return;

        // カメラの前方向
        Vector3 cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        // カメラの右方向
        Vector3 cameraRight = cameraTransform.right;
        cameraRight.y = 0f;
        cameraRight.Normalize();

        // 移動方向
        Vector3 movement =
            cameraForward * input.y +
            cameraRight * input.x;

        movement = Vector3.ClampMagnitude(movement, 1f);

        Vector3 newPosition =
            rb.position +
            movement * currentSpeed * Time.fixedDeltaTime;

        rb.MovePosition(newPosition);

        // プレイヤーの向き
        Vector3 lookDirection = cameraTransform.forward;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(lookDirection);

            rb.MoveRotation(
                Quaternion.Slerp(
                    rb.rotation,
                    targetRotation,
                    rotationSpeed * Time.fixedDeltaTime
                )
            );
        }
    }

    void Update()
    {
        if (isDead || isPaused || Time.timeScale == 0f)
            return;

        CheckLookItem();

        // Eキー：懐中電灯
        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            ToggleFlashlight();
        }

        // 右クリック：ライトON/OFF
        if (Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame)
        {
            ToggleFlashlightLight();
        }

        // Fキー：アイテム取得
        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            TryPickupItem();
        }
    }

    // ポーズ開始
    public void SetPause(bool pause)
    {
        isPaused = pause;

        if (pause)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // 倒された(消された)ときの処理: 操作停止 → ゲームオーバー → 非表示
    public void Die()
    {
        if (isDead)
            return;

        isDead = true;

        // 操作を止める
        SetPause(true);

        // 見ていたアイテムのハイライトを消す
        if (currentLookItem != null)
        {
            currentLookItem.SetHighlight(false);
            currentLookItem = null;
        }

        // ゲームオーバー画面へ
        if (Timer.Instance != null)
            Timer.Instance.GameOver();

        // プレイヤーを消す
        gameObject.SetActive(false);
    }

    // 懐中電灯の出し入れ
    void ToggleFlashlight()
    {
        flashlightIsHeld = !flashlightIsHeld;

        if (flashlightIsHeld)
        {
            flashlight.transform.SetParent(holdPoint, false);
            flashlight.transform.localPosition = Vector3.zero;
            flashlight.transform.localRotation = Quaternion.identity;
            flashlight.SetActive(true);

            flashlightIsOn = false;

            if (playerLight != null)
                playerLight.enabled = false;
        }
        else
        {
            flashlightIsOn = false;

            if (playerLight != null)
                playerLight.enabled = false;

            flashlight.SetActive(false);
            flashlight.transform.SetParent(null);
        }
    }

    // ライトON/OFF
    void ToggleFlashlightLight()
    {
        if (!flashlightIsHeld)
            return;

        flashlightIsOn = !flashlightIsOn;

        if (playerLight != null)
            playerLight.enabled = flashlightIsOn;
    }

    // アイテム取得
    void TryPickupItem()
    {
        if (currentLookItem == null)
            return;

        Item item = currentLookItem;
        currentLookItem = null;

        item.Pickup();
    }

    // 見ているアイテムを確認
    void CheckLookItem()
    {
        Item foundItem = null;

        if (cameraTransform != null)
        {
            Ray ray = new Ray(
                cameraTransform.position,
                cameraTransform.forward
            );

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                pickupDistance))
            {
                foundItem =
                    hit.collider.GetComponentInParent<Item>();
            }
        }

        if (currentLookItem != null &&
            currentLookItem != foundItem)
        {
            currentLookItem.SetHighlight(false);
        }

        currentLookItem = foundItem;

        if (currentLookItem != null)
        {
            currentLookItem.SetHighlight(true);
        }
    }
}