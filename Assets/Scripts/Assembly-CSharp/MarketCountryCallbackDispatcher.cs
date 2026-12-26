using System;
using System.Collections.Generic;
using UnityEngine;

public class MarketCountryCallbackDispatcher : MonoBehaviour
{
	private const string DispatcherObjectName = "MarketCountryCallbackDispatcher";

	private static readonly Queue<Action> queuedActions = new Queue<Action>();

	private static MarketCountryCallbackDispatcher instance;

	public static void EnsureExists()
	{
		if (!(instance != null))
		{
			GameObject gameObject = GameObject.Find("MarketCountryCallbackDispatcher");
			if (gameObject == null)
			{
				gameObject = new GameObject("MarketCountryCallbackDispatcher");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
			}
			instance = gameObject.GetComponent<MarketCountryCallbackDispatcher>();
			if (instance == null)
			{
				instance = gameObject.AddComponent<MarketCountryCallbackDispatcher>();
			}
		}
	}

	public static void RunNextUpdate(Action action)
	{
		if (action != null)
		{
			lock (queuedActions)
			{
				queuedActions.Enqueue(action);
			}
		}
	}

	private void Update()
	{
		while (true)
		{
			Action action = null;
			lock (queuedActions)
			{
				if (queuedActions.Count > 0)
				{
					action = queuedActions.Dequeue();
				}
			}
			if (action == null)
			{
				break;
			}
			action();
		}
	}
}
