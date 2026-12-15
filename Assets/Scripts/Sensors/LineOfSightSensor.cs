using Fusion;
using UnityEngine.AI;

namespace FusionCasualMMO
{
    /// <summary>
    /// 敵からターゲットまで視線が通っているかを、NavMesh のレイキャストでチェックするセンサー。
    /// </summary>
    public class LineOfSightSensor : EnemySensor
    {
        /// <summary>
        /// ターゲットが見えているかを調べ、敵のブラックボードの HasLineOfSight に書き込む。
        /// </summary>
        protected override void OnProcess(NetworkRunner runner)
        {
            // 注意：var で受け取ると、Blackboard（構造体）のコピーになる。
            // コピーを書き換えても本物は変わらないので、最後は Owner.Blackboard に直接書き込んでいる。
            var blackboard = Owner.Blackboard;

            // チェックのたびに、まず視線フラグをリセットする
            blackboard.HasLineOfSight = false;

            // ターゲットがいない、または見つからなければ終了
            if (blackboard.Target.IsValid == false)
                return;

            var target = runner.FindObject(blackboard.Target);
            if (target == null)
                return;

            // 敵とターゲットの間に障害物がないか、NavMesh のレイキャストでチェックする
            // （NavMesh.Raycast は、途中で NavMesh が途切れていたら true ＝ さえぎられている）
            bool blocked = NavMesh.Raycast(Owner.KCC.Position, target.transform.position, out _, NavMesh.AllAreas);
            Owner.Blackboard.HasLineOfSight = blocked == false;
        }
    }
}
