using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// プレイヤーの入力内容を保持する構造体。
    /// </summary>
    public struct GameplayInput
    {
        public Vector2 LookRotation;      // 視点の向き（x：上下の角度、y：左右の角度）
        public Vector2 LookPointerDelta; // 視点ポインターの移動量。必殺技（アルティメット）の位置を動かすのに使う
        public Vector2 RawMoveDirection; // WASD/スティックの生の入力（x：左右、y：前後）
        public bool Jump;                // ジャンプボタンが押されたか
        public bool Walk;                // 歩きボタンが押されているか
        public bool Interact;            // 調べる（宝箱を開けるなど）ボタンが押されたか

        // 押されたアビリティ（攻撃・スキル）ボタンの番号。0 は「押されていない」、1〜3 がボタン番号
        public int AbilityButton;
        // 配列で使いやすいよう、0始まりに直した番号（押されていなければ -1）
        public int AbilityIndex => AbilityButton - 1;

        /// <summary>
        /// カメラの向きを考慮した、ワールド空間での移動方向を返す。
        /// </summary>
        public Vector3 GetMoveDirection()
        {
            // 視点の向きを元に、正しい移動方向を計算する
            // （左右の角度 y だけを使った回転を作り、入力の向きをカメラ基準に回す）
            var lookRotation = Quaternion.Euler(0f, LookRotation.y, 0f);
            return lookRotation * new Vector3(RawMoveDirection.x, 0f, RawMoveDirection.y);
        }
    }

    /// <summary>
    /// Unity から受け取ったプレイヤーの入力を蓄積（累積）するクラス。
    /// </summary>
    // IAfterTick：Fusion のティック処理（FixedUpdateNetwork）が終わった直後に AfterTick が呼ばれるインターフェース。
    public sealed class PlayerInput : NetworkBehaviour, IAfterTick
    {
        // 公開メンバー

        public GameplayInput CurrentInput    => _input;          // 現在たまっている入力
        public Vector2       LookAngleLimit  => _lookAngleLimit; // 上下の視点角度の制限（最小, 最大）

        // 非公開メンバー

        [SerializeField]
        private Vector2 _lookAngleLimit = new (20f, 50f);

        private GameplayInput _input;          // 蓄積中の入力
        private InputActions _inputActions;    // Input System の自動生成クラス（キー割り当て）
        private bool _blockRotation;           // true の間は視点を回さない

        private bool _moveResetPending;        // 次の Update で移動入力をリセットする予約フラグ
        private Vector2 _previousPointerDelta; // 前フレームのマウス移動量（WebGL の飛び対策用）

        // 公開メソッド

        /// <summary>
        /// カメラの向きを初期状態に戻す。
        /// frontFacing が true ならプレイヤーの正面から、false なら背後から映す。
        /// </summary>
        public void ResetLookRotation(bool frontFacing = false)
        {
            if (frontFacing)
            {
                // カメラがプレイヤーの正面を、できるだけ低い位置から映す
                _input.LookRotation = new (_lookAngleLimit.x, transform.rotation.eulerAngles.y + 180f);
            }
            else
            {
                // 角度制限の中間の高さで、背後から見る
                _input.LookRotation = new ((_lookAngleLimit.x + _lookAngleLimit.y) * 0.5f, transform.rotation.eulerAngles.y);
            }

            // 視点の回転を再び許可する
            _blockRotation = false;
        }

        /// <summary>
        /// 視点の向きを外から指定する（角度制限はかける）。
        /// </summary>
        public void OverrideLookRotation(Vector2 lookRotation)
        {
            _input.LookRotation = ClampLookRotation(lookRotation);
        }

        /// <summary>
        /// アビリティを使う入力を、ボタンを押したことにして発生させる（画面上のボタンやAIから使う）。
        /// </summary>
        public void TriggerAbility(int ability)
        {
            _input.AbilityButton = ability;
        }

        /// <summary>
        /// 「調べる」入力を発生させる。
        /// </summary>
        public void TriggerInteraction()
        {
            _input.Interact = true;
        }

        /// <summary>
        /// 入力を丸ごと差し替える（自動操作の PlayerAI などから使う）。
        /// </summary>
        public void OverrideInput(GameplayInput input)
        {
            _input = input;
        }

        // MonoBehaviour の処理

        /// <summary>
        /// 有効になったときに、入力の受け付けを開始する。
        /// </summary>
        private void OnEnable()
        {
            // ??= ：まだ作られていなければ作る
            _inputActions ??= new InputActions();
            _inputActions.Enable();
        }

        /// <summary>
        /// 毎フレーム、キーボード・マウスの入力を読み取って蓄積する。
        /// </summary>
        private void Update()
        {
            if (UISkillTree.IsOpen)
            {
                // UI clicks must not leak into gameplay actions while the skill tree is open.
                _input.RawMoveDirection = default;
                _input.LookPointerDelta = default;
                _input.Jump = false;
                _input.Walk = false;
                _input.Interact = false;
                _input.AbilityButton = 0;
                _moveResetPending = false;
                return;
            }

            // カーソルがロックされているときだけ入力を蓄積する。
            // （メニューを開いているときなどは操作させない）
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            // 前のティックで使い終わった移動入力を、ここでリセットする（AfterTick で予約したもの）
            if (_moveResetPending)
            {
                _input.RawMoveDirection = default;
                _input.LookPointerDelta = default;

                _moveResetPending = false;
            }

            // キーボード/マウスの入力を蓄積する。次の FixedUpdateNetwork が呼ばれるまでに Update が複数回呼ばれることがあるため
            // （描画速度が Fusion のシミュレーションより速いとよく起こる）、入力の蓄積は必須（少なくともここでの視点回転については）。

            // マウス（または右スティック）の移動量を読む
            var pointerDelta = _inputActions.Player.Look.ReadValue<Vector2>();

            // WebGL ビルド（ブラウザ版）のときだけ有効になる補正処理
            #if UNITY_WEBGL && !UNITY_EDITOR
                if (Application.isMobilePlatform == false)
                {
                    if (Mathf.Abs(pointerDelta.x) > 40 || Mathf.Abs(pointerDelta.y) > 40)
                    {
                        // ポーリングレートの高いマウスを Chrome で使うと、ときどきカーソルが急に飛ぶ不具合があるので、それを防ぐ
                        pointerDelta = _previousPointerDelta;
                    }
                    else
                    {
                        // デスクトップの WebGL ビルドでは、なぜか感度がかなり高くなるので下げる
                        pointerDelta *= 0.8f;
                    }
                }
            #endif

            // ポインターの移動量を足し込む（ティックまでの間に何フレーム分あっても失われない）
            _previousPointerDelta = pointerDelta;
            _input.LookPointerDelta += pointerDelta;

            // 視点の回転：マウスの上下は視点の上下(x)、マウスの左右は視点の左右(y)に対応させる
            if (_blockRotation == false)
            {
                var lookDelta = new Vector2(-pointerDelta.y, pointerDelta.x);
                _input.LookRotation = ClampLookRotation(_input.LookRotation + lookDelta);
            }

            // 移動入力を読み、長さ1に正規化する（斜め移動が速くならないように）
            var moveDirection = _inputActions.Player.Move.ReadValue<Vector2>();
            _input.RawMoveDirection = moveDirection.normalized;


            // アビリティボタン：このフレームで押されたボタンの番号を記録する
            if (_inputActions.Player.Fire1.WasPressedThisFrame())
            {
                _input.AbilityButton = 1;
            }
            else if (_inputActions.Player.Fire2.WasPressedThisFrame())
            {
                _input.AbilityButton = 2;
            }
            else if (_inputActions.Player.Fire3.WasPressedThisFrame())
            {
                _input.AbilityButton = 3;
            }

            // |= ：一度でも true になったら、次のティックで使われるまで true のまま保つ
            _input.Jump |= _inputActions.Player.Jump.IsPressed();
            _input.Walk |= _inputActions.Player.Walk.IsPressed();
            _input.Interact |= _inputActions.Player.Interact.WasPressedThisFrame();
        }

        /// <summary>
        /// 無効になったときに、入力の受け付けを止める。
        /// </summary>
        private void OnDisable()
        {
            _inputActions.Disable();
        }

        // IAfterTick の実装

        /// <summary>
        /// ティック処理（FixedUpdateNetwork）の後に呼ばれる。使い終わった入力をリセットする。
        /// </summary>
        void IAfterTick.AfterTick()
        {
            // 入力を使い終わったらリセットして、次の変化を正しく検出できるようにする
            // 1回きりのアクションはすぐにリセットする
            _input.Jump = false;
            _input.Walk = false;
            _input.Interact = false;
            _input.AbilityButton = 0;

            // 移動と視点ポインターのリセットは、次の Update で行う。
            // FPS が低いと FUN（FixedUpdateNetwork）が複数回呼ばれることがあり、
            // 最初の FUN ループの後で移動が止まってしまうのを避けたいため。
            _moveResetPending = true;
        }

        // 非公開メソッド

        /// <summary>
        /// 視点の上下角度を、設定された範囲内に収める。
        /// </summary>
        private Vector2 ClampLookRotation(Vector2 lookRotation)
        {
            lookRotation.x = Mathf.Clamp(lookRotation.x, _lookAngleLimit.x, _lookAngleLimit.y);
            return lookRotation;
        }
    }
}
