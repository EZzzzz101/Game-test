using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("基础设置")]
    public Transform cameraTarget; // 拖入 Hierarchy 里的 Look Root (通常是角色的根节点)
    public float distanceFromTarget = 3f;

    [Header("灵敏度")]
    public float mouseSensitivity = 2f;// 鼠标滚轮

    [Header("角度限制")]
    public float topClamp = 70f;   // 向上看的极限角度
    public float bottomClamp = -30f; // 向下看的极限角度

    [Header("平滑度 (可选)")]
    public float smoothTime = 0.1f; // 数值越小越跟手，越大越有延迟感 (0 = 无平滑)

    // 输入系统
    private PlayerInput playerInput;
    private InputAction lookAction;

    // 相机旋转值
    private float cameraYaw;   // 左右转 (Y轴)
    private float cameraPitch; // 上下转 (X轴)

    // 平滑变量
    private float currentYaw;
    private float currentPitch;
    private Vector3 currentVelocity; // 用于位置平滑

    void Awake()
    {
        // 获取 PlayerInput 组件
        playerInput = GetComponent<PlayerInput>();
        if (playerInput == null)
        {
            Debug.LogError("未找到 PlayerInput 组件！请确保脚本挂在带有 PlayerInput 的物体上。");
            return;
        }

        // 获取 Look 输入动作
        lookAction = playerInput.actions["Look"];
    }

    void Start()
    {
        // 锁定鼠标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 初始化相机位置，避免第一帧闪烁
        if (cameraTarget != null)
        {
            transform.position = cameraTarget.position - cameraTarget.forward * distanceFromTarget;
        }
    }

    void Update()
    {
        if (cameraTarget == null) return;

        // 1. 获取鼠标输入
        Vector2 lookInput = lookAction.ReadValue<Vector2>();

        // 2. 累积旋转角度
        cameraYaw += lookInput.x * mouseSensitivity;
        cameraPitch -= lookInput.y * mouseSensitivity;

        // 3. 限制上下视角角度
        cameraPitch = Mathf.Clamp(cameraPitch, bottomClamp, topClamp);

        // 限制左右旋转（可选，如果不希望转圈超过360度可以取消注释）
        // cameraYaw = Mathf.Repeat(cameraYaw, 360);
    }

    void LateUpdate()
    {
        if (cameraTarget == null) return;

        // 4. 计算目标旋转
        // 注意：这里使用 Quaternion.Euler(pitch, yaw, 0)
        // 顺序很重要：X(俯仰), Y(偏航), Z(翻滚)
        Quaternion targetRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0);

        // 5. 计算目标位置
        // 基于目标位置，向后偏移距离
        Vector3 targetPosition = cameraTarget.position - (targetRotation * Vector3.forward * distanceFromTarget);

        // 6. 应用平滑 (如果 smoothTime 为 0 则直接瞬移)
        if (smoothTime > 0f)
        {
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, smoothTime);
        }
        else
        {
            transform.position = targetPosition;
        }

        // 7. 【关键修复】直接应用旋转，绝对不要用 LookAt
        // LookAt 会导致相机强行看向目标点，与上面的欧拉角计算冲突，产生抖动
        transform.rotation = targetRotation;
    }
}