using UnityEngine;                  // MonoBehaviour や Time など、Unity の基本機能を使うため
using TMPro;                        // TextMeshProUGUI（文字の表示）と TMP_InputField（入力欄）を使うため
using System.Collections;           // 今は使っていない（消しても動く）
using System;                       // 今は使っていない（消しても動く）
using System.Collections.Generic;   // List<string>（数を増やしたり減らしたりできる配列）を使うため
using System.Linq;                  // 今は使っていない（消しても動く）


/// <summary>
/// チャットの「見た目」を担当する。届いた文章を画面に並べ、入力欄を開いたり空にしたりする。
/// 通信はしないので、普通の MonoBehaviour にしている（通信は ChatManager の担当）。
/// </summary>
public class ChatUI : MonoBehaviour
{
    // チャットの履歴を表示する文字（Inspector で ChatText をドラッグして設定する）
    [SerializeField] private TextMeshProUGUI _chatText;
    // 画面に残しておく行数。これを超えたら古い行から消す
    [SerializeField] private int _maxLines = 8;

    // 文章を打つ入力欄（Inspector で入力欄をドラッグして設定する）
    [SerializeField] private TMP_InputField _chatInput;

    // 今、入力欄で文字を打っている最中か（isFocused：入力欄がキーボードの文字を受け取っている状態）
    // => を使った「プロパティ」で、変数のように読むと右側の結果が返る
    public bool IsTyping => _chatInput.isFocused;

    // 表示中のメッセージを、古い順にためておくリスト
    private List<string> _messages = new List<string>();

    // 外（ChatManager）から入力欄を使えるようにするためのプロパティ。読むだけで、差し替えはできない
    public TMP_InputField ChatInput => _chatInput;

    // シーンに1つだけある ChatUI を覚えておく変数
    // static：オブジェクトごとではなく、クラスに1つだけ持つ。参照を持っていない UIGameMenu や PlayerInput からも使えるようにするため
    private static ChatUI s_instance;

    // 入力を終えた（Enter・Esc・別の場所のクリックなど）フレームの番号。-1 は「まだ一度も終えていない」
    private int _closedFrame = -1;

    // チャットを使っている最中か（UIGameMenu と PlayerInput が、キー操作を無視するかどうかの判断に使う）
    // 入力中、または「入力を終えたのがこのフレーム」なら true
    // （スクリプトごとの Update の順番は決まっていないので、送信した同じフレームの Enter や Esc にも反応しないようにする）
    public static bool IsChatActive => s_instance != null &&
     (s_instance._chatInput.isFocused ||Time.frameCount == s_instance._closedFrame);


    /// <summary>
    /// Awake：最初に1回呼ばれる。準備をする。
    /// </summary>
    void Awake()
    {
        // 自分自身を static の変数に覚えさせる（ChatUI.IsChatActive から使うため）
        s_instance = this;
        // 入力が終わったら（終わり方は何でも）OnEndEdit を呼んでもらうように登録する
        _chatInput.onEndEdit.AddListener(OnEndEdit);
        // 最初は履歴を空にしておく（エディターで入れてあった仮の文字を消す）
        _chatText.text = "";
    }

    /// <summary>
    /// 入力が終わったときに呼ばれる。終わったフレームの番号を覚えておく。
    /// </summary>
    /// <param name="text">入力欄の文章（ここでは使わない）</param>
    private void OnEndEdit(string text)
    {
        // Time.frameCount：ゲームが始まってから何フレーム目か（通し番号）
        _closedFrame = Time.frameCount;
    }

    /// <summary>
    /// 新しいメッセージを1行追加して、画面の表示を更新する。
    /// </summary>
    /// <param name="message">追加する1行（例：「うぉんか:こんにちは」）</param>
    public void AddMessage(string message)
    {
        // リストの一番後ろにメッセージを追加する
        _messages.Add(message);

        // 行数が上限を超えたら
        if(_messages.Count > _maxLines)
        {
            // 一番古い（先頭の）メッセージを消す
            _messages.RemoveAt(0);
        }
        // リストの中身を改行（\n）でつないで1つの文字列にし、画面に表示する
        _chatText.text = string.Join("\n",_messages);
    }

    /// <summary>
    /// 入力欄を開いて、すぐに文字を打てる状態にする（T キーで ChatManager から呼ばれる）。
    /// </summary>
    public void OpenInput()
    {
        // 入力欄にフォーカスを当てる（マウスでクリックしなくても打ち始められる）
        _chatInput.ActivateInputField();
    }

    /// <summary>
    /// 入力欄を空にする（送信した後に ChatManager から呼ばれる）。
    /// </summary>
    public void ClearInput()
    {
        // 入力欄の文字を消す
        _chatInput.text = null;
    }
}
