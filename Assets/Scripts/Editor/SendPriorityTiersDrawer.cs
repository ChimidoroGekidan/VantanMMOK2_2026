using UnityEditor;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// SendPriorityByDistance の「段（Tier）」設定を、インスペクターで見やすく編集するための描画クラス（エディター専用）。
    /// 距離ごとに「どれくらいの頻度で同期を受け取るか（送信優先度）」を、色付きのバーで表示・ドラッグ編集できる。
    /// </summary>
    // CustomPropertyDrawer：指定した属性（Tiers）が付いた項目の、インスペクターでの見た目を自作する。
    [CustomPropertyDrawer(typeof(SendPriorityByDistance.TiersAttribute))]
    public sealed class SendPriorityTiersDrawer : PropertyDrawer
    {
        // 見た目の寸法（ピクセル）などの定数
        private const float BarHeight           = 24.0f;
        private const float ArrowHeadLength     = 12.0f;
        private const float BoundaryLabelHeight = 16.0f;
        private const float AddButtonSpacing    = 6.0f;
        private const float HandleWidth         = 8.0f;
        private const float MessageHeight       = 40.0f;
        private const float SwatchWidth         = 12.0f;
        private const float RemoveWidth         = 20.0f;
        private const float ColumnSpacing       = 20.0f;
        private const float EdgeSpacing         = 10.0f;
        private const float MinTierLength       = 0.1f;
        private const int   MaxPriority         = 127;

        // 各列のツールチップ（説明文）。優先度 X は「X 回に1回だけ受け取る」という意味で、0 は「まったく受け取らない」
        private const string NearTooltip     = "Distance from the local player where the tier starts.";
        private const string FarTooltip      = "Distance from the local player where the tier ends.";
        private const string PriorityTooltip = "Divides the rate at which the current client receives network state changes for this object.\n1 = Full send rate\n2 = Half send rate\nX = 1 / X send rate\nThe last tier can use 0 to stop receiving network state changes for this object completely.";

        private static readonly int _handleHash = "SendPriorityTiersHandle".GetHashCode();

        private static GUIStyle _segmentLabelStyle;
        private static GUIStyle _unitStyle;
        private static GUIStyle _removeButtonStyle;

        private float _dragBarRange;

        private static float _lineHeight => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        /// <summary>
        /// インスペクターでこの項目が使う高さを返す（Unity が描画前に呼ぶ）。
        /// 閉じていれば1行、開いていれば「バー＋段の行数＋ボタン＋メッセージ」の高さ。
        /// </summary>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (property.isExpanded == false)
                return EditorGUIUtility.singleLineHeight;

            float height = (Mathf.Max(1, property.arraySize) + 3) * _lineHeight + BarHeight + BoundaryLabelHeight + AddButtonSpacing;
            return GetMessage(property, out _) != null ? height + MessageHeight : height;
        }

        /// <summary>
        /// インスペクターに項目を描く（Unity が呼ぶ）。折りたたみ見出しと、開いているときは段の編集画面を描く。
        /// 値が変わったら Validate で正しい値に直す。
        /// </summary>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

            if (property.isExpanded)
            {
                int indentLevel = EditorGUI.indentLevel;

                EditorGUI.indentLevel++;
                Rect rect = EditorGUI.IndentedRect(new Rect(position.x, position.y + _lineHeight, position.width, position.height - _lineHeight));
                EditorGUI.indentLevel = 0;

                EditorGUI.BeginChangeCheck();
                DrawTiers(rect, property);
                if (EditorGUI.EndChangeCheck())
                {
                    Validate(property);
                }

                EditorGUI.indentLevel = indentLevel;
            }

            EditorGUI.EndProperty();
        }

        /// <summary>
        /// 段（Tier）の編集画面全体を描く：色付きバー、見出し、各段の行、「Add Tier」ボタン、注意メッセージ。
        /// </summary>
        private void DrawTiers(Rect rect, SerializedProperty tiers)
        {
            if (tiers.arraySize == 0)
            {
                Validate(tiers);
                GUI.changed = true;
            }

            Rect barRect = new Rect(rect.x, rect.y, rect.width - EdgeSpacing, BarHeight);
            DrawBar(barRect, tiers);

            Rect rowRect = new Rect(rect.x, barRect.yMax + BoundaryLabelHeight, rect.width, EditorGUIUtility.singleLineHeight);
            GetColumns(rowRect, out _, out Rect nearRect, out Rect farRect, out Rect priorityRect, out Rect removeRect);

            Rect priorityLabelRect = new Rect(priorityRect.x, priorityRect.y, removeRect.xMax - priorityRect.x, priorityRect.height);
            bool useLongLabels     = FitsWidth("Near Distance", nearRect) && FitsWidth("Far Distance", farRect) && FitsWidth("Send Priority", priorityLabelRect);

            EditorGUI.LabelField(nearRect,          new GUIContent(useLongLabels ? "Near Distance" : "Near",     NearTooltip),     EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(farRect,           new GUIContent(useLongLabels ? "Far Distance"  : "Far",      FarTooltip),      EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(priorityLabelRect, new GUIContent(useLongLabels ? "Send Priority" : "Priority", PriorityTooltip), EditorStyles.miniBoldLabel);

            int removeTier = -1;

            for (int i = 0; i < tiers.arraySize; ++i)
            {
                rowRect.y += _lineHeight;

                if (DrawTierRow(rowRect, tiers, i))
                {
                    removeTier = i;
                }
            }

            rowRect.y += _lineHeight + AddButtonSpacing;
            GetColumns(rowRect, out _, out _, out Rect addRect, out _, out _);
            bool addTier = GUI.Button(addRect, "Add Tier", EditorStyles.miniButton);

            string message = GetMessage(tiers, out MessageType messageType);
            if (message != null)
            {
                EditorGUI.HelpBox(new Rect(rect.x, rowRect.y + _lineHeight, rect.width, MessageHeight), message, messageType);
            }

            // 描画が終わってから、段の削除・追加を反映する（描画の途中で配列を変えないため）
            if (removeTier >= 0)
            {
                tiers.DeleteArrayElementAtIndex(removeTier);
            }
            else if (addTier)
            {
                AddTier(tiers);
            }
        }

        /// <summary>
        /// 距離に応じて色分けされたバーを描き、段の境目にドラッグ用のつまみを置く。最後の段は矢印（∞まで続く）で表す。
        /// </summary>
        private void DrawBar(Rect barRect, SerializedProperty tiers)
        {
            int   lastTier  = tiers.arraySize - 1;
            float barRange  = GetBarRange(tiers);
            Rect  scaleRect = new Rect(barRect.x, barRect.y, barRect.width * (lastTier + 1) / (lastTier + 2), barRect.height);

            // 描画のタイミング（Repaint）のときだけ、バーの色と文字を描く
            if (Event.current.type == EventType.Repaint)
            {
                _segmentLabelStyle ??= new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal    = { textColor = Color.black },
                };

                float startX            = barRect.x;
                float distanceLabelEndX = float.MinValue;

                for (int i = 0; i <= lastTier; ++i)
                {
                    float distance    = GetMaxDistance(tiers, i).floatValue;
                    float endX        = i < lastTier ? DistanceToX(scaleRect, distance, barRange) : barRect.xMax;
                    Rect  segmentRect = new Rect(startX, barRect.y, Mathf.Max(0.0f, endX - startX), barRect.height);

                    if (i < lastTier)
                    {
                        EditorGUI.DrawRect(segmentRect, GetTierColor(i, lastTier + 1));
                    }
                    else
                    {
                        segmentRect = DrawArrow(segmentRect, GetTierColor(i, lastTier + 1));
                    }

                    GUIContent priorityLabel = new GUIContent($"P{GetPriority(tiers, i).intValue}");
                    if (_segmentLabelStyle.CalcSize(priorityLabel).x < segmentRect.width)
                    {
                        GUI.Label(segmentRect, priorityLabel, _segmentLabelStyle);
                    }

                    if (i < lastTier)
                    {
                        GUIContent distanceLabel = new GUIContent($"{distance:0.#}m");
                        float      width         = EditorStyles.centeredGreyMiniLabel.CalcSize(distanceLabel).x;
                        Rect       labelRect     = new Rect(Mathf.Clamp(endX - width * 0.5f, barRect.x, barRect.xMax - width), barRect.yMax, width, BoundaryLabelHeight);

                        if (labelRect.x > distanceLabelEndX)
                        {
                            GUI.Label(labelRect, distanceLabel, EditorStyles.centeredGreyMiniLabel);
                            distanceLabelEndX = labelRect.xMax;
                        }
                    }

                    startX = endX;
                }
            }

            for (int i = 0; i < lastTier; ++i)
            {
                DrawHandle(scaleRect, tiers, i, barRange);
            }
        }

        /// <summary>
        /// 矢印の形の多角形を描き、矢じりを除いた本体部分の範囲を返す。
        /// </summary>
        private static Rect DrawArrow(Rect rect, Color color)
        {
            Rect bodyRect = new Rect(rect.x, rect.y, Mathf.Max(0.0f, rect.width - ArrowHeadLength), rect.height);

            using (new Handles.DrawingScope(color))
            {
                Handles.DrawAAConvexPolygon(new Vector3(rect.x, rect.y), new Vector3(bodyRect.xMax, rect.y), new Vector3(rect.xMax, rect.center.y), new Vector3(bodyRect.xMax, rect.yMax), new Vector3(rect.x, rect.yMax));
            }

            return bodyRect;
        }

        /// <summary>
        /// 段の境目のつまみを描き、マウスでドラッグして距離を変えられるようにする。
        /// </summary>
        private void DrawHandle(Rect barRect, SerializedProperty tiers, int tier, float barRange)
        {
            int                controlId    = GUIUtility.GetControlID(_handleHash, FocusType.Passive);
            SerializedProperty maxDistance  = GetMaxDistance(tiers, tier);
            float              x            = DistanceToX(barRect, maxDistance.floatValue, barRange);
            Rect               handleRect   = new Rect(x - HandleWidth * 0.5f, barRect.y, HandleWidth, barRect.height);
            Event              currentEvent = Event.current;

            EditorGUIUtility.AddCursorRect(handleRect, MouseCursor.ResizeHorizontal, controlId);

            // マウスの操作（イベント）の種類ごとに処理する
            // MouseDown：つまみを押した → ドラッグ開始 / MouseDrag：動かした → 距離を更新
            // MouseUp：離した → ドラッグ終了 / Repaint：描画のタイミング → つまみの線を描く
            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.MouseDown when currentEvent.button == 0 && handleRect.Contains(currentEvent.mousePosition):
                    GUIUtility.hotControl = controlId;
                    _dragBarRange         = barRange;
                    currentEvent.Use();
                    break;

                case EventType.MouseDrag when GUIUtility.hotControl == controlId:
                    float minDistance      = (tier > 0 ? GetMaxDistance(tiers, tier - 1).floatValue : 0.0f) + MinTierLength;
                    float maxDistanceLimit = tier < tiers.arraySize - 2 ? GetMaxDistance(tiers, tier + 1).floatValue - MinTierLength : _dragBarRange * (tiers.arraySize + 1) / tiers.arraySize;
                    float distance         = Mathf.Round(XToDistance(barRect, currentEvent.mousePosition.x, _dragBarRange) * 10.0f) / 10.0f;

                    maxDistance.floatValue = Mathf.Clamp(distance, minDistance, maxDistanceLimit);
                    GUI.changed            = true;
                    currentEvent.Use();
                    break;

                case EventType.MouseUp when GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    currentEvent.Use();
                    break;

                case EventType.Repaint:
                    bool  isActive  = GUIUtility.hotControl == controlId || handleRect.Contains(currentEvent.mousePosition);
                    float lineWidth = isActive ? 3.0f : 1.0f;

                    EditorGUI.DrawRect(new Rect(x - lineWidth * 0.5f, barRect.y, lineWidth, barRect.height), isActive ? Color.white : new Color(0.0f, 0.0f, 0.0f, 0.6f));
                    break;
            }
        }

        /// <summary>
        /// 1つの段の行（色見本・開始距離・終了距離・優先度・削除ボタン）を描く。削除ボタンが押されたら true。
        /// </summary>
        private bool DrawTierRow(Rect rowRect, SerializedProperty tiers, int tier)
        {
            int lastTier = tiers.arraySize - 1;

            GetColumns(rowRect, out Rect swatchRect, out Rect nearRect, out Rect farRect, out Rect priorityRect, out Rect removeRect);

            EditorGUI.DrawRect(new Rect(swatchRect.x, swatchRect.y + 3.0f, swatchRect.width, swatchRect.height - 6.0f), GetTierColor(tier, lastTier + 1));

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUI.FloatField(nearRect, tier > 0 ? GetMaxDistance(tiers, tier - 1).floatValue : 0.0f);
                DrawUnit(nearRect);

                if (tier == lastTier)
                {
                    EditorGUI.TextField(farRect, "∞");
                    DrawUnit(farRect);
                }
            }

            if (tier < lastTier)
            {
                EditorGUI.DelayedFloatField(farRect, GetMaxDistance(tiers, tier), GUIContent.none);
                DrawUnit(farRect);
            }

            EditorGUI.DelayedIntField(priorityRect, GetPriority(tiers, tier), GUIContent.none);

            DrawTooltip(nearRect,     NearTooltip);
            DrawTooltip(farRect,      FarTooltip);
            DrawTooltip(priorityRect, PriorityTooltip);

            _removeButtonStyle ??= new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 12,
                padding  = new RectOffset(0, 0, 0, 1),
            };

            using (new EditorGUI.DisabledScope(lastTier == 0))
            {
                return GUI.Button(removeRect, "×", _removeButtonStyle);
            }
        }

        /// <summary>
        /// 入力欄の右端に単位「m」を表示する。
        /// </summary>
        private static void DrawUnit(Rect fieldRect)
        {
            _unitStyle ??= new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleRight,
                padding   = new RectOffset(0, 4, 0, 0),
            };

            GUI.Label(fieldRect, "m", _unitStyle);
        }

        /// <summary>
        /// 指定範囲に、マウスを乗せたときの説明文（ツールチップ）だけを付ける。
        /// </summary>
        private static void DrawTooltip(Rect rect, string tooltip)
        {
            GUI.Label(rect, new GUIContent(string.Empty, tooltip));
        }

        /// <summary>
        /// 文字列が指定範囲の幅に収まるか調べる（収まらなければ短い見出しを使う）。
        /// </summary>
        private static bool FitsWidth(string label, Rect rect)
        {
            return EditorStyles.miniBoldLabel.CalcSize(new GUIContent(label)).x <= rect.width;
        }

        /// <summary>
        /// 1行を「色見本・開始・終了・優先度・削除」の列に分けた範囲を計算する。
        /// out：結果を引数で返す書き方。
        /// </summary>
        private static void GetColumns(Rect rowRect, out Rect swatchRect, out Rect nearRect, out Rect farRect, out Rect priorityRect, out Rect removeRect)
        {
            swatchRect = new Rect(rowRect.x, rowRect.y, SwatchWidth, rowRect.height);
            removeRect = new Rect(rowRect.xMax - EdgeSpacing - RemoveWidth, rowRect.y, RemoveWidth, rowRect.height);

            float x          = swatchRect.xMax + EdgeSpacing;
            float fieldWidth = Mathf.Max(0.0f, (removeRect.x - EdgeSpacing - x - 2.0f * ColumnSpacing) / 3.0f);
            float fieldStep  = fieldWidth + ColumnSpacing;

            nearRect     = new Rect(x,                    rowRect.y, fieldWidth, rowRect.height);
            farRect      = new Rect(x + fieldStep,        rowRect.y, fieldWidth, rowRect.height);
            priorityRect = new Rect(x + 2.0f * fieldStep, rowRect.y, fieldWidth, rowRect.height);
        }

        /// <summary>
        /// 段を1つ追加する。距離は前の段の2倍、優先度は前の段より1大きくする。
        /// </summary>
        private static void AddTier(SerializedProperty tiers)
        {
            int   lastTier         = tiers.arraySize - 1;
            float previousDistance = lastTier > 0 ? GetMaxDistance(tiers, lastTier - 1).floatValue : 0.0f;

            ++tiers.arraySize;

            GetMaxDistance(tiers, lastTier).floatValue = GetDefaultDistance(previousDistance);
            GetPriority(tiers, lastTier + 1).intValue  = GetPriority(tiers, lastTier).intValue + 1;
        }

        /// <summary>
        /// 設定値を正しい範囲に直す：最低1段、最後の段は距離∞、優先度は 1〜127（最後の段だけ 0 も可）。
        /// </summary>
        private static void Validate(SerializedProperty tiers)
        {
            if (tiers.arraySize == 0)
            {
                tiers.arraySize                = 1;
                GetPriority(tiers, 0).intValue = 1;
            }

            int   lastTier         = tiers.arraySize - 1;
            float previousDistance = 0.0f;

            for (int i = 0; i <= lastTier; ++i)
            {
                SerializedProperty maxDistance = GetMaxDistance(tiers, i);
                SerializedProperty priority    = GetPriority(tiers, i);

                if (i == lastTier)
                {
                    maxDistance.floatValue = float.PositiveInfinity;
                }
                else if (float.IsFinite(maxDistance.floatValue) == false || maxDistance.floatValue < 0.0f)
                {
                    maxDistance.floatValue = GetDefaultDistance(previousDistance);
                }

                priority.intValue = Mathf.Clamp(priority.intValue, i == lastTier ? 0 : 1, MaxPriority);
                previousDistance  = maxDistance.floatValue;
            }
        }

        /// <summary>
        /// 設定の問題点（距離や優先度が前の段より小さい）や、注意事項を文章で返す。問題がなければ null。
        /// </summary>
        private static string GetMessage(SerializedProperty tiers, out MessageType messageType)
        {
            messageType = MessageType.Warning;

            int    lastTier        = tiers.arraySize - 1;
            string distanceWarning = null;
            string priorityWarning = null;

            for (int i = 0; i <= lastTier; ++i)
            {
                if (distanceWarning == null && i < lastTier && GetMaxDistance(tiers, i).floatValue <= (i > 0 ? GetMaxDistance(tiers, i - 1).floatValue : 0.0f))
                {
                    distanceWarning = $"Far distance in tier {i + 1} must be higher than previous tier.";
                }

                int priority = GetPriority(tiers, i).intValue;

                if (priorityWarning == null && i > 0 && priority <= GetPriority(tiers, i - 1).intValue && (i < lastTier || priority != 0))
                {
                    priorityWarning = $"Send Priority in tier {i + 1} must be higher than previous tier.";
                }
            }

            if (distanceWarning != null && priorityWarning != null)
                return $"{distanceWarning}\n{priorityWarning}";
            if (distanceWarning != null || priorityWarning != null)
                return distanceWarning ?? priorityWarning;

            messageType = MessageType.Info;

            if (GetPriority(tiers, lastTier).intValue != 0)
                return null;

            float nearDistance = lastTier > 0 ? GetMaxDistance(tiers, lastTier - 1).floatValue : 0.0f;
            return $"From {nearDistance:0.#}m distance the current client won't receive network state changes for this object at all.";
        }

        /// <summary>
        /// 新しい段の初期距離：前の段の2倍（最初は 10m）。
        /// </summary>
        private static float GetDefaultDistance(float previousDistance)
        {
            return previousDistance > 0.0f ? previousDistance * 2.0f : 10.0f;
        }

        /// <summary>
        /// バーに表示する距離の範囲（∞を除いた一番遠い境目の距離）を求める。
        /// </summary>
        private static float GetBarRange(SerializedProperty tiers)
        {
            float maxDistance = MinTierLength;

            for (int i = 0; i < tiers.arraySize - 1; ++i)
            {
                maxDistance = Mathf.Max(maxDistance, GetMaxDistance(tiers, i).floatValue);
            }

            return maxDistance;
        }

        /// <summary>
        /// 距離 → バー上の横位置（ピクセル）に変換する。
        /// </summary>
        private static float DistanceToX(Rect barRect, float distance, float barRange)
        {
            return barRect.x + barRect.width * Mathf.Max(0.0f, distance / barRange);
        }

        /// <summary>
        /// バー上の横位置（ピクセル）→ 距離に変換する（DistanceToX の逆）。
        /// </summary>
        private static float XToDistance(Rect barRect, float x, float barRange)
        {
            return barRange * Mathf.Max(0.0f, (x - barRect.x) / barRect.width);
        }

        /// <summary>
        /// 段の色を決める：近い段は緑、遠い段ほど赤に近づける（HSV の色相を変える）。
        /// </summary>
        private static Color GetTierColor(int tier, int tierCount)
        {
            float hue = tierCount > 1 ? Mathf.Lerp(0.33f, 0.0f, tier / (float)(tierCount - 1)) : 0.33f;
            return Color.HSVToRGB(hue, 0.45f, EditorGUIUtility.isProSkin ? 0.7f : 0.85f);
        }

        /// <summary>
        /// 指定した段の MaxDistance（終了距離）の設定値を取り出す。
        /// SerializedProperty：インスペクターから値を読み書きするための仕組み（元に戻す操作にも対応する）。
        /// </summary>
        private static SerializedProperty GetMaxDistance(SerializedProperty tiers, int tier)
        {
            return tiers.GetArrayElementAtIndex(tier).FindPropertyRelative(nameof(SendPriorityByDistance.Tier.MaxDistance));
        }

        /// <summary>
        /// 指定した段の Priority（送信優先度）の設定値を取り出す。
        /// </summary>
        private static SerializedProperty GetPriority(SerializedProperty tiers, int tier)
        {
            return tiers.GetArrayElementAtIndex(tier).FindPropertyRelative(nameof(SendPriorityByDistance.Tier.Priority));
        }
    }
}
