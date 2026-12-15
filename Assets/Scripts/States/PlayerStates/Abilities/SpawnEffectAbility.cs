using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// 狙いを見ながら、ゲームワールドにエフェクトを置けるアビリティ（必殺技）。
    /// 真上から見下ろす狙い用の視点に切り替わり、最大距離の範囲内でエフェクトを正確に配置できる。
    /// </summary>
    public class SpawnEffectAbility : Ability
    {
        // 非公開メンバー

        [SerializeField, Tooltip("Visual indicator shown during effect placement")]
        private GameObject _targetingObject; // 狙っている場所を示す目印
        [SerializeField, Tooltip("Network-synchronized effect prefab to spawn")]
        private NetworkObject _spawnEffectPrefab; // 置くエフェクト（炎など）のプレハブ
        [SerializeField, Tooltip("Maximum distance from the player where the effect can be placed")]
        private float _maxDistanceFromPlayer = 15f; // プレイヤーから置ける最大距離
        [SerializeField, Tooltip("Sensitivity of the targeting pointer movement")]
        private float _pointerSensitivity = 0.3f; // マウスで狙いを動かす感度
        [SerializeField, Tooltip("Layer mask for valid effect placement surfaces")]
        private LayerMask _placementLayer; // 置ける地面のレイヤー
        [SerializeField, Tooltip("Movement speed while placing the effect")]
        private float _playerSpeed = 2f; // 狙っている間の移動速度
        [SerializeField, Tooltip("Rotation speed while placing the effect")]
        private float _playerRotationSpeed = 8f; // 狙っている間の回転速度
        [SerializeField, Tooltip("Sound played when entering effect placement mode")]
        private AudioSetup _activationSound; // 狙い始めの音
        [SerializeField, Tooltip("Sound played when canceling effect placement")]
        private AudioSetup _cancelSound; // キャンセルの音

        private Vector3 _currentOffset; // プレイヤーから狙いの位置までのずれ
        private Quaternion _abilityRotation; // 狙い始めたときの向き（狙いの操作の基準）
        private Vector3 _autoPlaceTarget; // AI 用：自動で置く位置（default なら指定なし）

        private Vector2 _lookRotation; // 今のカメラの角度
        private Vector2 _targetLookRotation; // 目標のカメラの角度（見下ろし）

        private Vector3 _currentRenderOffset; // 目印の表示用のずれ（なめらかに動かす）

        // 公開メソッド

        /// <summary>
        /// AI（PlayerAI）用：指定した位置に自動で置くよう頼む。
        /// </summary>
        public void RequestAutoPlace(Vector3 worldTarget)
        {
            _autoPlaceTarget = worldTarget;
        }

        // Ability の処理

        /// <summary>
        /// OnInitialize：最初に1回呼ばれる。目印を隠しておく。
        /// </summary>
        protected override void OnInitialize()
        {
            base.OnInitialize();

            _targetingObject.SetActive(false);
        }

        /// <summary>
        /// ステートに入ったとき（狙い開始）：狙いの状態をリセットし、目印を出し、見下ろし視点を準備する。
        /// </summary>
        protected override void OnEnterState()
        {
            base.OnEnterState();

            // 配置の状態をリセットする
            _currentOffset = Vector3.zero;
            _currentRenderOffset = Vector3.zero;
            _autoPlaceTarget = default;
            _abilityRotation = Quaternion.Euler(0f, Owner.Input.CurrentInput.LookRotation.y, 0f);

            _targetingObject.transform.position = Owner.KCC.Position;
            _targetingObject.SetActive(true);

            // 真上から見下ろすカメラ視点を設定する
            _lookRotation = Owner.Input.CurrentInput.LookRotation;
            _targetLookRotation = _lookRotation;
            _targetLookRotation.x = 50f; // 見下ろす角度は固定
        }

        /// <summary>
        /// ステート中、ティックごとに呼ばれる：移動と狙いを更新し、ボタンで「置く」か「キャンセル」する。
        /// </summary>
        protected override void OnFixedUpdate()
        {
            base.OnFixedUpdate();

            UpdatePlayerPosition();
            UpdateEffectPosition();

            // AI から自動配置を頼まれていれば、その位置（最大距離まで）にすぐ置く
            if (_autoPlaceTarget != default)
            {
                var offset = _autoPlaceTarget - Owner.KCC.Position;
                offset.y = 0f;
                _currentOffset = Vector3.ClampMagnitude(offset, _maxDistanceFromPlayer);
                _autoPlaceTarget = default;

                PlaceEffect();
                return;
            }

            // エフェクトの配置確定を処理する
            if (Owner.Input.CurrentInput.AbilityIndex == 0)
            {
                PlaceEffect();
            }
            else if (Owner.Input.CurrentInput.AbilityIndex == 1)
            {
                // アビリティのキャンセルを処理する
                Machine.ForceDeactivateState(StateId);

                Owner.PlaySoundEffect(_cancelSound);

                // クールダウンを消して、すぐにまたアビリティを使えるようにする
                SetCooldown(0f);
            }
        }

        /// <summary>
        /// ステートを出るとき：目印を隠す。
        /// </summary>
        protected override void OnExitState()
        {
            base.OnExitState();

            _targetingObject.SetActive(false);
        }

        /// <summary>
        /// 見た目の処理：狙い始めの音を出す。
        /// </summary>
        protected override void OnEnterStateRender()
        {
            base.OnEnterStateRender();

            Owner.PlaySoundEffect(_activationSound);
        }

        /// <summary>
        /// 見た目の処理：目印をなめらかに動かし、カメラを見下ろし視点にする（自分が操作するプレイヤーだけ）。
        /// </summary>
        protected override void OnRender()
        {
            base.OnRender();

            if (HasStateAuthority == false)
                return;

            // 狙い用オブジェクトの位置と回転を滑らかに更新する
            _currentRenderOffset = Vector3.Lerp(_currentRenderOffset, _currentOffset, Time.deltaTime * 30f);
            _targetingObject.transform.SetPositionAndRotation(Owner.KCC.Position + _currentRenderOffset, _abilityRotation * Quaternion.Euler(90f, 0f, 0f));

            // 真上から見下ろすカメラ視点へ滑らかに切り替える
            _lookRotation = Vector2.Lerp(_lookRotation, _targetLookRotation, Time.deltaTime * 8f);
            Owner.Input.OverrideLookRotation(_lookRotation);
        }

        // 非公開メソッド

        /// <summary>
        /// 現在の狙いの位置にエフェクトを生成し、アビリティを終了する。
        /// </summary>
        private void PlaceEffect()
        {
            var effectPosition = Owner.KCC.Position + _currentOffset;

            // レイキャストで、エフェクトを地面の高さに合わせる
            if (Runner.GetPhysicsScene().Raycast(effectPosition + Vector3.up * 4f, Vector3.down, out RaycastHit hitInfo, 8f, _placementLayer))
            {
                effectPosition = hitInfo.point;
            }

            // エフェクトをネットワーク上に生成し（全員に見える）、カメラを揺らして、ステートを終える
            Runner.Spawn(_spawnEffectPrefab, effectPosition);

            Owner.CameraShake.PlayShake(0.5f, 1.2f);

            Machine.ForceDeactivateState(StateId);
        }

        /// <summary>
        /// エフェクトを配置している間の、プレイヤーの移動と回転を更新する
        /// </summary>
        private void UpdatePlayerPosition()
        {
            var input = Owner.Input.CurrentInput;
            var desires = Owner.Desires;

            var moveDirection = input.GetMoveDirection();

            // 移動方向へ向かってプレイヤーを滑らかに回転させる
            if (moveDirection != Vector3.zero)
            {
                var currentRotation = Owner.KCC.TransformRotation;
                var targetRotation = Quaternion.LookRotation(moveDirection);
                desires.Rotation = Quaternion.Lerp(currentRotation, targetRotation, _playerRotationSpeed * Runner.DeltaTime);
            }

            desires.MoveVelocity = moveDirection * _playerSpeed;
        }

        /// <summary>
        /// プレイヤーの入力を元に、エフェクトの配置位置を更新する
        /// </summary>
        private void UpdateEffectPosition()
        {
            // 入力から、位置をどれだけ動かしたいかを計算する
            var desiredChange = _abilityRotation * (Owner.Input.CurrentInput.LookPointerDelta.X0Y() * _pointerSensitivity);
            var desiredDirection = _currentOffset + desiredChange;

            // 方向（長さ1）と距離に分ける
            float distance = 0f;
            if (desiredDirection != Vector3.zero)
            {
                distance = desiredDirection.magnitude;
                desiredDirection /= distance;
            }

            // エフェクトの距離を上限内に収める
            _currentOffset = desiredDirection * Mathf.Min(distance, _maxDistanceFromPlayer);;
        }
    }
}
