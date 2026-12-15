using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// メインのエディターが接続した後に送る、Multiplayer Play Mode 用のコマンド。
    /// これを受け取った仮想プレイヤー（Virtual Players）は、同じセッションに参加する。
    /// </summary>
    // [Serializable]：エディター間でこのクラスの中身を送れるようにするための指定
    [Serializable]
    public class MppmJoinCommand : FusionMppmCommand
    {
        // 参加してほしいセッションの名前（メインのエディターが入ったセッション）
        public string SessionName;

        /// <summary>
        /// 仮想プレイヤー側でコマンドを受け取ったときに実行される。
        /// </summary>
        public override void Execute()
        {
            // ゲームを再生していなければ何もしない
            if (Application.isPlaying == false)
                return;

            // シーンからメニュー画面を探す。見つからなければ何もしない
            var gameMenu = UnityEngine.Object.FindAnyObjectByType<UIGameMenu>();
            if (gameMenu == null)
                return;

            // メニューに同じセッション名を入れて、ゲームを開始させる
            gameMenu.JoinSession(SessionName);
        }
    }
}
