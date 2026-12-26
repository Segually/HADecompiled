using System;
using System.Collections.Generic;
using UnityEngine;

public class AgeSignalsCallbackDispatcher : MonoBehaviour
{
	private const string DispatcherObjectName = "AgeSignalsCallbackDispatcher";

	private static readonly object queueLock;

	private static readonly Queue<Action> incomingActions;

	private static AgeSignalsCallbackDispatcher instance;

	private readonly Queue<Action> readyActions;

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
