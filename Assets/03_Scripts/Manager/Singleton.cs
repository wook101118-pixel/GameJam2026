using UnityEngine;

public class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
	private static bool _init = false;
	private static T _instance;

	public static T Instance
	{
		get
		{
			if (_instance == null)
			{
				// Scene changes destroy the old instance, so look for the new scene's one.
				T found = FindAnyObjectByType<T>();

				if (found != null)
				{
					_instance = found;
				}
				else if (_init == false)
				{
					// Create only once: OnDisable may call this while a scene is closing.
					GameObject go = new GameObject($"@{typeof(T).Name}");
					_instance = go.AddComponent<T>();
				}

				_init = true;
			}

			return _instance;
		}
	}
}
