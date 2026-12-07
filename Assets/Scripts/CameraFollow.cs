using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // 把 Player 拖到这里

    // LateUpdate 会在玩家移动和旋转处理完毕后执行
    void LateUpdate()
    {
        if (target == null) return;

        // 核心逻辑：相机的 X、Y 永远等于玩家的 X、Y
        // 相机的 Z 轴必须是 -10，否则 2D 游戏会看不到东西
        transform.position = new Vector3(target.position.x, target.position.y, -10f);
    }
}