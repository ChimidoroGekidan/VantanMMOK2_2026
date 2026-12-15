using UnityEngine;
using TMPro;
using System.Collections;
using System;
using System.Collections.Generic;
using Unity.AppUI.Core;
using System.Linq;


public class ChatUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _chatText;
    [SerializeField] private int _maxLines = 8;
    private List<string> _messages = new List<string>();

    void Awake()
    {
        _chatText.text = "";
    }
    
    public void AddMessage(string message)
    {
        _messages.Add(message);

        if(_messages.Count > _maxLines)
        {
            _messages.RemoveAt(0);
        }
        _chatText.text = string.Join("\n",_messages);
    }
}
