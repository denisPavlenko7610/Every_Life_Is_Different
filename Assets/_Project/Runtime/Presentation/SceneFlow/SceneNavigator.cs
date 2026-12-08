using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Presentation.SceneFlow
{
	public sealed class SceneNavigator
	{
		public bool IsLoading { get; private set; }

		public Awaitable LoadAsync(string sceneName)
		{
			if (string.IsNullOrWhiteSpace(sceneName))
			{
				throw new ArgumentException("Scene name must not be empty.", nameof(sceneName));
			}

			if (IsLoading)
			{
				throw new InvalidOperationException("A scene is already loading.");
			}

			IsLoading = true;

			return Run(sceneName);
		}

		private async Awaitable Run(string sceneName)
		{
			try
			{
				AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

				if (operation == null)
				{
					throw new InvalidOperationException("Failed to start loading scene '" + sceneName + "'.");
				}

				while (!operation.isDone)
				{
					await Awaitable.NextFrameAsync();
				}
			}
			finally
			{
				IsLoading = false;
			}
		}
	}
}
