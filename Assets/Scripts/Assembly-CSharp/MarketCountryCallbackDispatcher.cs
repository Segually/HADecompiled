using System;
using System.Collections.Generic;
using UnityEngine;

public class MarketCountryCallbackDispatcher : MonoBehaviour
{
	private const string DispatcherObjectName = "MarketCountryCallbackDispatcher";

	private static readonly Queue<Action> queuedActions;

	private static MarketCountryCallbackDispatcher instance;

	public static void EnsureExists()
	{
	}

	public static void RunNextUpdate(Action action)
	{
	}

	private void Update()
	{
	}
}
