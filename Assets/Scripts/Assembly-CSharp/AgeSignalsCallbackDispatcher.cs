using System;
using System.Collections.Generic;
using UnityEngine;

public class AgeSignalsCallbackDispatcher : MonoBehaviour
{
	private const string DispatcherObjectName = "AgeSignalsCallbackDispatcher";

	private static readonly object queueLock = new object();

	private static readonly Queue<Action> incomingActions = new Queue<Action>();

	private static AgeSignalsCallbackDispatcher instance;

	private readonly Queue<Action> readyActions = new Queue<Action>();

	public static void EnsureExists()
	{
		if (!(instance != null))
		{
			GameObject gameObject = GameObject.Find("AgeSignalsCallbackDispatcher");
			if (gameObject == null)
			{
				gameObject = new GameObject("AgeSignalsCallbackDispatcher");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
			}
			instance = gameObject.GetComponent<AgeSignalsCallbackDispatcher>();
			if (instance == null)
			{
				instance = gameObject.AddComponent<AgeSignalsCallbackDispatcher>();
			}
		}
	}

	public static void RunNextUpdate(Action action)
	{
		if (action != null)
		{
			lock (queueLock)
			{
				incomingActions.Enqueue(action);
			}
		}
	}

	private void Update()
	{
		while (readyActions.Count > 0)
		{
			readyActions.Dequeue()();
		}
		lock (queueLock)
		{
			while (incomingActions.Count > 0)
			{
				readyActions.Enqueue(incomingActions.Dequeue());
			}
		}
	}
}
