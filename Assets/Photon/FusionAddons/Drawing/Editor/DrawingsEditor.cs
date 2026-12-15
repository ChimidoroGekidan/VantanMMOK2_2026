namespace Fusion.Addons.Drawing.Editor
{
	using System;
	using System.Collections.Generic;
	using System.Reflection;
	using UnityEditor;

	public sealed class DrawingsEditor : EditorWindow
	{
		private static readonly MemberInfo  _sceneInfo = typeof(Draw).GetField($"{nameof(Draw.Scene)}", BindingFlags.Static | BindingFlags.Public);
		private static readonly MemberInfo  _gameInfo  = typeof(Draw).GetField($"{nameof(Draw.Game)}",  BindingFlags.Static | BindingFlags.Public);
		private static readonly List<Entry> _entries   = new List<Entry>();

		[MenuItem("Tools/Fusion/Drawings")]
		public static void ShowWindow()
		{
			GetWindow<DrawingsEditor>("Fusion Drawings");
		}

		private void OnEnable()
		{
			_entries.Clear();

			foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
			{
				foreach (Type type in assembly.GetTypes())
				{
					foreach (FieldInfo fieldInfo in type.GetFields(BindingFlags.Static | BindingFlags.Public))
					{
						if (fieldInfo == _gameInfo || fieldInfo == _sceneInfo)
							continue;

						if (fieldInfo.FieldType == typeof(Drawing))
						{
							_entries.Add(new Entry
							{
								Name       = fieldInfo.Name,
								GetDrawing = () => fieldInfo.GetValue(null) as Drawing,
							});
						}
					}

					foreach (PropertyInfo propertyInfo in type.GetProperties(BindingFlags.Static | BindingFlags.Public))
					{
						if (propertyInfo.PropertyType == typeof(Drawing) && propertyInfo.GetMethod != null)
						{
							_entries.Add(new Entry
							{
								Name       = propertyInfo.Name,
								GetDrawing = () => propertyInfo.GetValue(null) as Drawing,
							});
						}
					}
				}
			}
		}

		private void OnGUI()
		{
			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.LabelField("Group", EditorStyles.boldLabel);
			EditorGUILayout.LabelField("Draw Target", EditorStyles.boldLabel);
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.BeginHorizontal();
			Draw.Scene.IsVisible = EditorGUILayout.ToggleLeft(nameof(Draw.Scene), Draw.Scene.IsVisible);
			EditorGUI.BeginDisabledGroup(true);
			EditorGUILayout.EnumPopup(Draw.Scene.DrawTarget);
			EditorGUI.EndDisabledGroup();
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.BeginHorizontal();
			Draw.Game.IsVisible = EditorGUILayout.ToggleLeft(nameof(Draw.Game), Draw.Game.IsVisible);
			EditorGUI.BeginDisabledGroup(true);
			EditorGUILayout.EnumPopup(Draw.Game.DrawTarget);
			EditorGUI.EndDisabledGroup();
			EditorGUILayout.EndHorizontal();

			foreach (Entry entry in _entries)
			{
				Drawing drawing = entry.GetDrawing();
				if (drawing == null)
					continue;

				EditorGUILayout.BeginHorizontal();

				drawing.IsVisible  = EditorGUILayout.ToggleLeft(entry.Name, drawing.IsVisible);
				drawing.DrawTarget = (EDrawTarget)EditorGUILayout.EnumPopup(drawing.DrawTarget);

				EditorGUILayout.EndHorizontal();
			}
		}

		private sealed class Entry
		{
			public string        Name;
			public Func<Drawing> GetDrawing;
		}
	}
}
