namespace Fusion.Addons.Drawing
{
	using System;
	using System.Collections.Generic;
	using UnityEngine;
	using UnityEngine.LowLevel;
	using UnityEngine.PlayerLoop;
	using UnityEngine.Rendering;

#if UNITY_EDITOR
	[UnityEditor.InitializeOnLoad]
#endif
	internal static class DrawingUpdater
	{
		private static int    _frame;
		private static double _time;

		private static List<Action<int, float>>  _updateCallbacks = new List<Action<int, float>>();
		private static List<Action<int, Camera>> _drawCallbacks   = new List<Action<int, Camera>>();

		internal static void Subscribe(Action<int, float> updateCallback, Action<int, Camera> drawCallback)
		{
			if (updateCallback == null)
				throw new ArgumentNullException(nameof(updateCallback));
			if (drawCallback == null)
				throw new ArgumentNullException(nameof(drawCallback));

			_updateCallbacks.Remove(updateCallback);
			_updateCallbacks.Add(updateCallback);

			_drawCallbacks.Remove(drawCallback);
			_drawCallbacks.Add(drawCallback);
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void InitializeRuntime()
		{
			PlayerLoopSystem playerLoop = PlayerLoop.GetCurrentPlayerLoop();
			for (int i = 0; i < playerLoop.subSystemList.Length; ++i)
			{
				if (playerLoop.subSystemList[i].type == typeof(PostLateUpdate))
				{
					List<PlayerLoopSystem> list = new List<PlayerLoopSystem>(playerLoop.subSystemList[i].subSystemList);
					list.Add(new PlayerLoopSystem
					{
						type = typeof(DrawingUpdater),
						updateDelegate = OnLateUpdate
					});
					playerLoop.subSystemList[i].subSystemList = list.ToArray();
					break;
				}
			}
			PlayerLoop.SetPlayerLoop(playerLoop);

			Camera.onPreCull -= OnPreCullCamera;
			Camera.onPreCull += OnPreCullCamera;

			RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
			RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
		}

		private static void OnLateUpdate()
		{
			if (Application.isPlaying == false)
				return;

			_frame = Time.frameCount;
			_time  = Time.unscaledTimeAsDouble;

			for (int i = 0, count = _updateCallbacks.Count; i < count; ++i)
			{
				_updateCallbacks[i].Invoke(Time.frameCount, Time.unscaledDeltaTime);
			}
		}

		private static void OnPreCullCamera(Camera camera)
		{
			if (Application.isPlaying == false)
				return;

			for (int i = 0, count = _drawCallbacks.Count; i < count; ++i)
			{
				_drawCallbacks[i].Invoke(Time.frameCount, camera);
			}
		}

		private static void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
		{
			if (Application.isPlaying == false)
				return;

			for (int i = 0, count = _drawCallbacks.Count; i < count; ++i)
			{
				_drawCallbacks[i].Invoke(Time.frameCount, camera);
			}
		}

#if UNITY_EDITOR
		[UnityEditor.InitializeOnLoadMethod]
		private static void InitializeEditor()
		{
			_time = UnityEditor.EditorApplication.timeSinceStartup;

			UnityEditor.EditorApplication.update -= EditorUpdate;
			UnityEditor.EditorApplication.update += EditorUpdate;

			UnityEditor.SceneView.duringSceneGui -= DuringSceneGui;
			UnityEditor.SceneView.duringSceneGui += DuringSceneGui;
		}

		private static void EditorUpdate()
		{
			double editorTime = UnityEditor.EditorApplication.timeSinceStartup;
			float  deltaTime  = (float)(editorTime - _time);

			++_frame;
			_time = editorTime;

			if (Application.isPlaying == true)
				return;

			for (int i = 0, count = _updateCallbacks.Count; i < count; ++i)
			{
				_updateCallbacks[i].Invoke(_frame, deltaTime);
			}
		}

		private static void DuringSceneGui(UnityEditor.SceneView sceneView)
		{
			if (Application.isPlaying == true)
				return;

			for (int i = 0, count = _drawCallbacks.Count; i < count; ++i)
			{
				_drawCallbacks[i].Invoke(_frame, sceneView.camera);
			}
		}
#endif
	}
}
