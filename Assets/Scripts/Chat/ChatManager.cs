using UnityEngine;              // Debug.Log や PlayerPrefs など、Unity の基本機能を使うため
using Fusion;                   // NetworkBehaviour や RPC など、Photon Fusion の機能を使うため
using UnityEngine.InputSystem;  // Keyboard.current（新しい Input System のキーボード）を使うため

namespace FusionCasualMMO       // ほかのサンプルのスクリプトと同じ名前空間（クラスの「名字」）に入れる
{
    /// <summary>
    /// チャットの「通信」を担当する。文章を全員に送り、届いた文章を ChatUI に渡して表示してもらう。
    /// シーンに1つだけ置き、NetworkObject（Object Interest は Global）と一緒に付けて使う。
    /// </summary>
    // NetworkBehaviour：通信の機能（Spawned、RPC など）を使えるようにした MonoBehaviour の仲間
    public class ChatManager : NetworkBehaviour
    {

        // 画面への表示を担当する ChatUI（Inspector でドラッグして設定する）
        [SerializeField] private ChatUI _chatUI;


        /// <summary>
        /// Spawned：通信の準備ができたときに呼ばれる（Start のネットワーク版）。接続するまでは呼ばれない。
        /// </summary>
        public override void Spawned()
        {
            // 親クラス（NetworkBehaviour）の Spawned も実行しておく
            base.Spawned();
            // 接続できたので、隠しておいた入力欄を表示する
            _chatUI.ChatInput.gameObject.SetActive(true);
            // 準備ができたことを Console に出す（動作確認用）
            Debug.Log("チャットの準備ができました！");
            // 入力欄で Enter を押して確定したら、SendChat を呼んでもらうように登録する
            // （メソッド名だけを渡す。SendChat() とカッコを付けると「今すぐ実行」の意味になる）
            _chatUI.ChatInput.onSubmit.AddListener(SendChat);

        }

        /// <summary>
        /// Despawned：切断などでネットワークから消えるときに呼ばれる（OnDestroy のネットワーク版）。
        /// </summary>
        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // 切断時はシーンが読み込み直されるので、ChatUI が先に消えていることがある。残っているときだけ処理する
            if (_chatUI != null)
            {
                // Spawned で登録した SendChat を外す（つなぎ直すたびに登録が重ならないようにする後片付け）
                _chatUI.ChatInput.onSubmit.RemoveListener(SendChat);
            }
        }


        /// <summary>
        /// 毎フレーム：T キーが押されたら、チャットの入力欄を開く。
        /// </summary>
        void Update()
        {
            // まだ通信の準備ができていなければ、ここで終わる（早期リターン）。Update は接続前から動いているため
            if (Object == null || Object.IsValid == false) return;

            // すでに入力中なら何もしない（文章の中で「t」を打っても、入力欄を開き直さないようにする）
            if (_chatUI.IsTyping) return;

            // 今つながっているキーボードを取得する（キーボードがない環境では null になる）
            Keyboard keyboard = Keyboard.current;
            // キーボードがあり、このフレームで T キーが押されたら
            if (keyboard != null && keyboard.tKey.wasPressedThisFrame)
            {
                // 入力欄にフォーカスを当てて、すぐに文字を打てる状態にする
                _chatUI.OpenInput();
            }
        }

        /// <summary>
        /// 入力欄で Enter を押したときに呼ばれる（Spawned で onSubmit に登録してある）。入力された文章を全員に送る。
        /// </summary>
        /// <param name="text">入力欄に打たれた文章</param>
        public void SendChat(string text)
        {
            // まだ通信の準備ができていなければ送らない（準備前に RPC を呼ぶとエラーになる）
            if (Object == null || Object.IsValid == false) return;

            // 空欄や空白だけの文章なら送らない
            if (string.IsNullOrWhiteSpace(text)) return;

            // 自分のニックネームを取り出す（メニューの「ニックネーム」欄の値が、この名前で端末に保存されている）
            string nickname = PlayerPrefs.GetString("PlayerName");
            // ニックネームと文章を、RPC で全員（自分も含む）に送る
            RPC_SendChat(nickname,text);

            // 送り終わったので、入力欄を空にする
            _chatUI.ClearInput();
        }

        /// <summary>
        /// RPC：全員の端末で実行されるメソッド。届いたニックネームと文章を、画面のチャット欄に追加する。
        /// </summary>
        /// <param name="nickname">送った人のニックネーム</param>
        /// <param name="message">送られてきた文章</param>
        /// <param name="info">送り状のような情報（info.Source で送った人の番号がわかる）。Fusion が自動で入れる</param>
        // RpcSources.All：誰でも送れる / RpcTargets.All：自分も含む全員の端末で実行する
        // （RPC のメソッド名は、RPC で始めるか終わる決まりがある）
        [Rpc(RpcSources.All, RpcTargets.All)]
        public void RPC_SendChat(string nickname,string message, RpcInfo info = default)
        {
            // 動作確認用に Console へ出していた行（今は使っていない）
            // Debug.Log($"{info.Source}{message}");

            // 「ニックネーム:文章」の形にして、ChatUI に表示してもらう
            _chatUI.AddMessage($"{nickname}:{message}");
        }
    }

}


