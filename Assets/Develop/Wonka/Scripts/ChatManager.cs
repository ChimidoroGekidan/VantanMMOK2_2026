using UnityEngine;
using Fusion;
using UnityEngine.InputSystem;

namespace FusionCasualMMO
{
    public class ChatManager : NetworkBehaviour
    {

        [SerializeField] private ChatUI _chatUI;

        public override void Spawned()
        {
            base.Spawned();
            Debug.Log("チャットの準備ができました！");
        }


        // Update is called once per frame
        void Update()
        {
            if (Object == null || Object.IsValid == false) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tKey.wasPressedThisFrame)
            {
                RPC_SendChat("こんにちは");
            }
        }

        [Rpc(RpcSources.All, RpcTargets.All)]
        public void RPC_SendChat(string message, RpcInfo info = default)
        {
           // Debug.Log($"{info.Source}{message}");

            _chatUI.AddMessage($"{info.Source}{message}");
        }
    }

}


