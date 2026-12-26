using System.Collections;
using UnityEngine;

public class CreatureBrainAscendant : MonoBehaviour, CreatureBrainInterface
{
	private enum state
	{
		roaming = 0,
		attacking_target = 1,
		override_return_to_spawn = 2
	}

	private state curr_state;

	private int roam_to_new_position_timer;

	private int roam_to_new_position_timer_max;

	private int notice_player_timer;

	private int notice_player_timer_max;

	private float dist_return_to_spawn;

	private bool casted_initial_perk;

	public void Init()
	{
	}

	public IEnumerator Think()
	{
		return null;
	}

	private void TryCastInitialPerk()
	{
	}

	public void TriggerOnReachDesiredMoveAt()
	{
	}

	public void TickBrain()
	{
	}

	public void OnFallOffWorld()
	{
	}

	public void ReactOnHit(GameObject hit_by)
	{
	}
}
