using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SharedCreature : MonoBehaviour
{
	public enum brain_type_t
	{
		none = 0,
		local_player = 1,
		net_player = 2,
		aggressive = 3,
		neutral = 4,
		fearful = 5,
		companion = 6,
		guard = 7,
		auto_set = 8,
		wolf_pack = 9,
		ghost = 10,
		aggressive_perks = 11,
		ascendant = 12
	}

	public static float H = 0.3f;

	private FakeTransform spotter = new FakeTransform();

	public LiteModel myCreatureModel;

	public bool attack_anm_playing;

	public GameObject levelDisplay;

	public GameObject teleport_particle;

	public GameObject movement_smoother;

	public bool isDying;

	public bool isMoving;

	public bool isQuickTagging;

	public List<string> quickTagEffects = new List<string>();

	public PerkData quickTagPerkData;

	public int quickTagPerkLevel;

	public bool snapped_to_chair_obj;

	public float walk_speed_;

	public InventoryItem hat_ = new InventoryItem("");

	public InventoryItem body_ = new InventoryItem("");

	public InventoryItem hand_ = new InventoryItem("");

	public string base_skin_material = "";

	public int level;

	public float default_size = 1f;

	public int hp_regen;

	public float ai_lockon_range;

	public float wander_dist;

	public bool is_local_mob;

	public List<string> synced_target_ids;

	private brain_type_t cached_brain_type;

	public bool deleted;

	private bool reached_desired_location;

	private int last_footstep_sound;

	private Vector3 prev_step_sound_pos;

	private bool model_down_in_water;

	private string prev_applied_skin = "";

	public float perk_attack_speed_mod = 1f;

	public float perk_speed_mod_ = -1f;

	private Vector3 cached_move_to;

	public string creature_name;

	public Color creature_type_col;

	public int icon_id;

	private IEnumerator regen_health_t;

	public brain_type_t brain_type
	{
		get
		{
			return cached_brain_type;
		}
		set
		{
			cached_brain_type = value;
		}
	}

	public void Init()
	{
		walk_speed_ = 0f;
		level = 0;
		hp_regen = 0;
	}

	public void ReplaceCreatureModel(List<string> new_parents, LiteModel.context model_context)
	{
		LiteModel liteModel = myCreatureModel;
		GameObject hybridLite = CreatureMorpher.Instance.GetHybridLite_(new_parents, model_context);
		hybridLite.transform.SetParent(liteModel.transform.parent);
		CreatureMorpherUtils.Instance.SetLocalHeight(hybridLite, Vector3.zero);
		hybridLite.transform.localRotation = liteModel.transform.localRotation;
		hybridLite.transform.localScale = liteModel.transform.localScale;
		myCreatureModel = hybridLite.GetComponent<LiteModel>();
		UnityEngine.Object.Destroy(liteModel.gameObject);
	}

	public void ReCalcHpMaxAndHpRegen()
	{
		int num = level;
		int hp_regen;
		if (base.gameObject == GameController.Instance.player)
		{
			int hpMaxPlayer = CombatControl.GetHpMaxPlayer(num, CombatControl.Instance.CalcCombatSlider(CombatControl.slider_type.health));
			GetComponent<Combatant>().HP_max = hpMaxPlayer;
			hp_regen = CombatControl.GetHpRegenPlayer(hpMaxPlayer, CombatControl.Instance.CalcCombatSlider(CombatControl.slider_type.health_recharge));
		}
		else
		{
			int hpMaxMob = CombatControl.GetHpMaxMob(num);
			GetComponent<Combatant>().HP_max = hpMaxMob;
			hp_regen = CombatControl.GetHpRegenMob(hpMaxMob);
		}
		GetComponent<SharedCreature>().hp_regen = hp_regen;
	}

	public void Delete()
	{
		if (!deleted)
		{
			deleted = true;
			if (levelDisplay != null)
			{
				UnityEngine.Object.Destroy(levelDisplay);
			}
			if (teleport_particle != null)
			{
				UnityEngine.Object.Destroy(teleport_particle.gameObject);
			}
		}
	}

	public void EndSittingInChair()
	{
		snapped_to_chair_obj = false;
		SetMoveTo(base.transform.position);
		base.transform.position += Vector3.up * 0.75f;
		if (GetComponent<SphereCollider>() != null)
		{
			GetComponent<SphereCollider>().enabled = true;
		}
		if (GetComponent<Rigidbody>() != null)
		{
			GetComponent<Rigidbody>().isKinematic = false;
		}
	}

	public Vector3 DestinationWithSpacing(Vector3 curr_pos, Vector3 destination, float spacing)
	{
		return destination + (curr_pos - destination).normalized * spacing;
	}

	private void OnDestroy()
	{
		Delete();
		if (levelDisplay != null)
		{
			UnityEngine.Object.Destroy(levelDisplay);
		}
	}

	public Quaternion GetSpotterRotation()
	{
		return spotter.rotation;
	}

	public void ResetHeight()
	{
		GetComponent<Rigidbody>().velocity = Vector3.zero;
		base.transform.position = new Vector3(base.transform.position.x, 1.5f, base.transform.position.z);
		base.gameObject.layer = 0;
	}

	public void ShowLevelupParticles(bool show_text_too, float delay)
	{
		StartCoroutine(ShowLevelupParticlesCoroutine(show_text_too, delay));
	}

	private IEnumerator ShowLevelupParticlesCoroutine(bool show_overhead, float delay)
	{
		yield return new WaitForSeconds(delay);
		UnityEngine.Object.Instantiate(GameController.Instance.type_friendly_levelup_particles).transform.position = new Vector3(base.transform.position.x, 0f, base.transform.position.z);
		if (show_overhead)
		{
			GameController.Instance.showOverheadNotif("LEVEL UP", TorsoPosition(), base.transform.localScale.x, true, false);
		}
	}

	public void RedrawEquipment()
	{
		string currSkin = GetCurrSkin();
		Material mat = null;
		if (!Startup.StringNullOrEmpty(currSkin))
		{
			mat = MobControl.Instance.GetSkinMaterialByName(currSkin);
		}
		myCreatureModel.ApplyHat((hat_.item_name != "" && inventory_ctr.Instance.GetItemType(hat_) == inventory_ctr.inv_type_t.helmet) ? hat_ : new InventoryItem(""), mat);
		myCreatureModel.ApplyArmor((body_.item_name != "" && inventory_ctr.Instance.GetItemType(body_) == inventory_ctr.inv_type_t.armor) ? body_ : new InventoryItem(""), mat);
		myCreatureModel.ApplyWeapon((hand_.item_name != "" && inventory_ctr.Instance.GetItemType(hand_) == inventory_ctr.inv_type_t.holdable) ? hand_ : new InventoryItem(""), mat);
	}

	public void OnEquipmentChanged()
	{
		if (base.gameObject == GameController.Instance.player)
		{
			inventory_ctr.Instance.UpdateManaMods(hat_.item_name);
		}
		UpdateSize();
		UpdateSkinMaterial();
		RedrawEquipment();
	}

	public void VisuallyAttack()
	{
		if (attack_anm_playing)
		{
			return;
		}
		attack_anm_playing = true;
		if (inventory_ctr.Instance.IsRangedWeaponItem(hand_))
		{
			LaunchRangedWeaponProjectile();
		}
		else
		{
			if (hand_.item_name == "")
			{
				if (myCreatureModel != null)
				{
					myCreatureModel.StartAnimation(3);
				}
				return;
			}
			PlayMeleeWeaponSlashStartAudio();
		}
		AttackAnimationControl.Instance.CreateAttackAnimationPrefabForSampling(hand_.item_name, this);
	}

	public void TrySitInChairObj(string chair_interactable_id)
	{
		if (!ChunkControl.Instance.active_interactibles.ContainsKey(chair_interactable_id))
		{
			return;
		}
		GameObject gameObject = ChunkControl.Instance.active_interactibles[chair_interactable_id];
		Transform transform = gameObject.transform.Find("target");
		if (transform == null)
		{
			transform = gameObject.transform.parent.Find("target");
		}
		if (transform == null)
		{
			return;
		}
		Interactable component = transform.transform.parent.GetComponent<Interactable>();
		if (component == null)
		{
			component = transform.transform.parent.Find("Interactable").GetComponent<Interactable>();
		}
		if (component == null)
		{
			return;
		}
		if (GetComponent<SphereCollider>() != null)
		{
			GetComponent<SphereCollider>().enabled = false;
		}
		if (GetComponent<Rigidbody>() != null)
		{
			GetComponent<Rigidbody>().isKinematic = true;
		}
		if (movement_smoother != null)
		{
			UnityEngine.Object.Destroy(movement_smoother);
		}
		SetMoveTo(base.transform.position);
		base.transform.position = transform.position + Vector3.up * H;
		spotter.rotation = transform.transform.rotation;
		string item_name = component.item_name;
		if (InventoryUtils.IsChairObject(item_name))
		{
			myCreatureModel.StartAnimation(4);
		}
		else if (InventoryUtils.IsBedObject(item_name))
		{
			myCreatureModel.StartAnimation(5);
		}
		snapped_to_chair_obj = true;
	}

	private void FixedUpdate()
	{
		if (levelDisplay != null)
		{
			MobControl.Instance.SnapOverheadCreature(base.transform.localScale.x, TorsoPosition(), (RectTransform)levelDisplay.transform, 35f);
		}
		base.transform.rotation = Quaternion.Lerp(base.transform.rotation, spotter.rotation, Time.deltaTime * 8f);
		if (!isDying)
		{
			if (is_local_mob && !GameController.Instance.pause)
			{
				if (AtDestination())
				{
					if (!reached_desired_location)
					{
						reached_desired_location = true;
						GetComponent<CreatureBrain>().custom_brain.TriggerOnReachDesiredMoveAt();
					}
				}
				else if (reached_desired_location)
				{
					reached_desired_location = false;
				}
				GetComponent<CreatureBrain>().custom_brain.TickBrain();
			}
			if (!snapped_to_chair_obj && (!GameController.Instance.pause || AtDestination()))
			{
				float final_speed;
				if (hat_.item_name == "Speed Helm")
				{
					final_speed = MovementInteractionControl.player_walk_speed_SPEED_HELM;
				}
				else if (isQuickTagging)
				{
					final_speed = MovementInteractionControl.player_walk_speed_RAM;
				}
				else
				{
					final_speed = walk_speed_;
					if (perk_speed_mod_ != -1f)
					{
						final_speed = perk_speed_mod_ * final_speed;
					}
				}
				if (Vector3.Distance(prev_step_sound_pos, base.transform.position) > 0.9f)
				{
					TryStepSound();
					prev_step_sound_pos = base.transform.position;
				}
				SmoothShiftPosition(cached_move_to, base.gameObject, final_speed);
				if (movement_smoother != null)
				{
					SmoothShiftPosition(cached_move_to, movement_smoother, final_speed);
				}
			}
		}
		if (snapped_to_chair_obj)
		{
			return;
		}
		if (attack_anm_playing)
		{
			if (myCreatureModel.animation_complete)
			{
				OnAttackAnimationComplete();
			}
		}
		else if (AtDestination())
		{
			if (isMoving)
			{
				if (myCreatureModel != null)
				{
					myCreatureModel.StartAnimation(0);
				}
				isMoving = false;
			}
		}
		else if (!isMoving)
		{
			if (myCreatureModel != null)
			{
				myCreatureModel.StartAnimation(1);
			}
			isMoving = true;
		}
	}

	public bool AtDestination()
	{
		return Vector3.Distance(new Vector3(base.transform.position.x, 0f, base.transform.position.z), new Vector3(cached_move_to.x, 0f, cached_move_to.z)) < 0.75f;
	}

	private void TryStepSound()
	{
		if (!(GetComponent<Rigidbody>() == null) && Mathf.Abs(GetComponent<Rigidbody>().velocity.y) > 0.1f)
		{
			return;
		}
		switch (last_footstep_sound)
		{
		case 2:
			last_footstep_sound = ((UnityEngine.Random.value >= 0.5f) ? 1 : 0);
			break;
		case 1:
			last_footstep_sound = ((UnityEngine.Random.value >= 0.5f) ? 2 : 0);
			break;
		case 0:
			last_footstep_sound = ((UnityEngine.Random.value < 0.5f) ? 1 : 2);
			break;
		}
		bool flag;
		if (ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.lava)
		{
			flag = true;
		}
		else if (ChunkControl.Instance.player_zone != "overworld")
		{
			flag = false;
			if (InventoryUtils.IsCaveObject(ZoneDataControl.Instance.curr_zonedata.house_item.item_name))
			{
				if (base.gameObject == GameController.Instance.player)
				{
					CustomTeleporterControl.Instance.TryReEnableTeleporterButtonIfOutOfBounds();
				}
				if (ZoneDataControl.Instance.curr_zonedata.house_item.item_name == "Ocean Cave Entrance")
				{
					flag = ChunkControl.Instance.GetCaveFloorModelBelow(base.gameObject) != 1;
				}
			}
		}
		else
		{
			int overworldBiomeBelow = ChunkControl.Instance.GetOverworldBiomeBelow(base.gameObject, false);
			flag = (overworldBiomeBelow == 7 || overworldBiomeBelow == 4) && ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.none;
		}
		float num = 1f;
		if (IsBig())
		{
			CameraAnglesControl.Instance.giant_shake_screen();
			num = Mathf.InverseLerp(10f, 5f, Vector3.Distance(base.transform.position, GameController.Instance.prev_player_pos));
		}
		if (flag)
		{
			if (!model_down_in_water)
			{
				base.transform.Find("model goes here").localPosition = Vector3.down * 0.7f;
				model_down_in_water = true;
			}
			if (ShouldPlayStepSfx())
			{
				bool flag2 = !IsBig();
				AudioControl.Instance.PlayFootstepSound(base.gameObject, flag2 ? "water" : "giant", last_footstep_sound, flag2 ? 1f : 0.5f, num * (flag2 ? 0.23f : 0.4f));
			}
			if (ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.lava && is_local_mob)
			{
				string combat_name = GetComponent<Combatant>().combat_name;
				int num2 = (int)((float)GetComponent<Combatant>().HP_max * 0.15f);
				if (num2 == 0)
				{
					num2 = 1;
				}
				PerkData perkData = PerkControl.Instance.ClonePerkForCasting("perk_ignite", base.gameObject);
				perkData.all_effects["EFFECT_BURN"].data["Damage"] = num2.ToString() ?? "";
				PerkControl.Instance.ApplyInitialCastOnto(perkData, 1, combat_name, 1, base.gameObject);
			}
			if (GraphicsControl.Instance.ShowNonPlayerSplashes() || !(base.gameObject != GameController.Instance.player))
			{
				GameObject gameObject = UnityEngine.Object.Instantiate((ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.lava) ? GameController.Instance.splash_lava_prefab : GameController.Instance.splash_prefab);
				gameObject.transform.position = new Vector3(base.transform.position.x, 0f, base.transform.position.z);
				float x = base.transform.localScale.x;
				ParticleSystem component = gameObject.GetComponent<ParticleSystem>();
				ParticleSystem.MainModule main = component.main;
				main.startSize = x * 0.368421f + 0.231578f;
				ParticleSystem.ShapeModule shape = component.shape;
				shape.radius = x * 0.710826f + -0.410526f;
				component.Emit((int)(x * 2.631578f + 2.368421f));
				ParticleSystem component2 = gameObject.transform.Find("ring").GetComponent<ParticleSystem>();
				ParticleSystem.MainModule main2 = component2.main;
				main2.startSize = x * 3.947368f + 1.052631f;
				component2.Emit(1);
			}
			return;
		}
		if (model_down_in_water)
		{
			base.transform.Find("model goes here").localPosition = Vector3.down * 0.3f;
			model_down_in_water = false;
		}
		if (InventoryUtils.IsHeavenDimension(ZoneDataControl.Instance.curr_zonedata.house_item.item_name) && ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.none && ChunkControl.Instance.IsChunkFullyLoadedOrMidload(ChunkControl.Instance.GetChunkString(base.transform.position)))
		{
			base.gameObject.layer = 8;
		}
		if (ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position) == ChunkControl.pathway_type.bouncy && is_local_mob)
		{
			float value = UnityEngine.Random.value;
			Rigidbody component3 = GetComponent<Rigidbody>();
			int num3 = ((value < 0.02f) ? UnityEngine.Random.Range(25, 35) : UnityEngine.Random.Range(8, 15));
			component3.velocity = Vector3.up * num3;
		}
		if (!ShouldPlayStepSfx())
		{
			return;
		}
		if (IsBig())
		{
			AudioControl.Instance.PlayFootstepSound(base.gameObject, "giant", last_footstep_sound, 0.7f, num * 0.4f);
			return;
		}
		string sfx_name;
		float num4;
		float pitch = 1f;
		switch (ChunkControl.Instance.GetPathwayTypeBeneathMe(base.transform.position))
		{
		case ChunkControl.pathway_type.none:
			if (ChunkControl.Instance.player_zone == "overworld" || InventoryUtils.IsPureDimension(ZoneDataControl.Instance.curr_zonedata.house_item.item_name))
			{
				switch (ChunkControl.Instance.GetOverworldBiomeBelow(base.gameObject, false))
				{
				case 2:
				case 5:
					sfx_name = "sand";
					num4 = 0.85f;
					break;
				case 1:
					sfx_name = "snow";
					num4 = 0.43f;
					break;
				default:
					sfx_name = "grass";
					num4 = 0.55f;
					break;
				}
				break;
			}
			if (InventoryUtils.IsCaveObject(ZoneDataControl.Instance.curr_zonedata.house_item.item_name))
			{
				string item_name = ZoneDataControl.Instance.curr_zonedata.house_item.item_name;
				if (item_name == "Snow Cave Entrance" || item_name == "Ocean Cave Entrance")
				{
					sfx_name = "sand";
					num4 = 0.85f;
				}
				else if (item_name == "Desert Cave Entrance")
				{
					sfx_name = "gravel";
					num4 = 0.43f;
				}
				else
				{
					sfx_name = "grass";
					num4 = 0.55f;
				}
				break;
			}
			if (InventoryUtils.IsHellDimension(ZoneDataControl.Instance.curr_zonedata.house_item.item_name))
			{
				sfx_name = "stone";
				num4 = 0.82f;
				break;
			}
			switch (InventoryUtils.GetBuildingType(ZoneDataControl.Instance.curr_zonedata.house_item.item_name))
			{
			case InventoryUtils.building_type.shack:
			case InventoryUtils.building_type.upstairs_room:
				sfx_name = "wood";
				num4 = 0.5f;
				break;
			case InventoryUtils.building_type.mansion:
			case InventoryUtils.building_type.castle:
				if (ChunkControl.Instance.IsMansionWoodFloorBeneathMe(base.transform.position))
				{
					sfx_name = "wood";
					num4 = 0.5f;
				}
				else
				{
					sfx_name = "stone";
					num4 = 0.82f;
				}
				break;
			case InventoryUtils.building_type.underground_room:
			case InventoryUtils.building_type.warehouse:
				sfx_name = "stone";
				num4 = 0.82f;
				break;
			case InventoryUtils.building_type.tent:
				sfx_name = "sand";
				num4 = 0.85f;
				break;
			case InventoryUtils.building_type.igloo:
				sfx_name = "snow";
				num4 = 0.85f;
				break;
			case InventoryUtils.building_type.windmill:
				if (ChunkControl.Instance.IsWindmillWoodFloorBeneathMe(base.transform.position))
				{
					sfx_name = "wood";
					num4 = 0.5f;
				}
				else
				{
					sfx_name = "stone";
					num4 = 0.82f;
				}
				break;
			default:
				return;
			}
			break;
		case ChunkControl.pathway_type.gravel:
			sfx_name = "gravel";
			num4 = 0.43f;
			break;
		case ChunkControl.pathway_type.stone:
			sfx_name = "stone";
			num4 = 0.82f;
			break;
		case ChunkControl.pathway_type.sand:
			sfx_name = "sand";
			num4 = 0.85f;
			break;
		case ChunkControl.pathway_type.bouncy:
			pitch = UnityEngine.Random.Range(0.8f, 1.2f);
			sfx_name = "bounce";
			num4 = 0.82f;
			break;
		default:
			return;
		}
		AudioControl.Instance.PlayFootstepSound(base.gameObject, sfx_name, last_footstep_sound, pitch, num * num4);
	}

	public bool IsTargettingPlayerOrMyCompanions(bool check_player, bool check_my_companions)
	{
		if (is_local_mob)
		{
			foreach (GameObject target in GetComponent<CreatureBrain>().GetTargetList())
			{
				if (check_player && GameController.Instance.player != null && target == GameController.Instance.player)
				{
					return true;
				}
				if (target != null && check_my_companions && target.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature)
				{
					SharedCreature component = target.GetComponent<SharedCreature>();
					if (component.is_local_mob && component.brain_type == brain_type_t.companion)
					{
						return true;
					}
				}
			}
			return false;
		}
		string globalString = PlayerData.Instance.GetGlobalString("username_lower");
		foreach (string synced_target_id in synced_target_ids)
		{
			if (check_player && GameController.Instance.player != null && synced_target_id == globalString)
			{
				return true;
			}
			if (check_my_companions && MobControl.Instance.active_combatants.ContainsKey(synced_target_id))
			{
				GameObject gameObject = MobControl.Instance.active_combatants[synced_target_id];
				if (gameObject.GetComponent<Combatant>().mob_type == Combatant.TYPE_T.creature)
				{
					SharedCreature component2 = gameObject.GetComponent<SharedCreature>();
					if (component2.is_local_mob && component2.brain_type == brain_type_t.companion)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public bool IsBig()
	{
		return base.transform.localScale.x > 1.05f;
	}

	public void UpdateSize()
	{
		float num = 0f;
		foreach (DurationEffect duration_effect in GetComponent<PerkReceiver>().duration_effects)
		{
			if (duration_effect.time_remaining > 0f)
			{
				float num2 = duration_effect.GetFloat("Player Size", "%");
				if (num2 > num && num2 != -1f)
				{
					num = num2;
				}
			}
		}
		if (num == 0f)
		{
			float equipmentScale = InventoryUtils.GetEquipmentScale(hat_.item_name, body_.item_name);
			if (equipmentScale == 1f)
			{
				base.transform.localScale = Vector3.one * default_size;
				GetComponent<Combatant>().scale = default_size;
			}
			else
			{
				base.transform.localScale = equipmentScale * Vector3.one;
				GetComponent<Combatant>().scale = equipmentScale;
			}
		}
		else
		{
			base.gameObject.transform.localScale = Vector3.one * num * 0.01f;
			base.gameObject.GetComponent<Combatant>().scale = num * 0.01f;
		}
		if (base.gameObject == GameController.Instance.player)
		{
			float creature_scale_view_mod = 1f;
			if (num != 0f)
			{
				float x = base.transform.localScale.x;
				float num3 = ((x < 1f) ? 0.8f : 0.16f);
				creature_scale_view_mod = num3 * (x - 1f + 1f / num3);
			}
			CameraAnglesControl.Instance.creature_scale_view_mod = creature_scale_view_mod;
			if (GraphicsControl.Instance.GraphicsLevel_() == GraphicsControl.graphics_level.normal)
			{
				CameraAnglesControl.Instance.OnVisionChanged();
			}
		}
	}

	public string GetCurrSkin()
	{
		string text = "";
		foreach (DurationEffect duration_effect in GetComponent<PerkReceiver>().duration_effects)
		{
			if (duration_effect.time_remaining > 0f)
			{
				string @string = duration_effect.GetString("Change skin mat");
				if (@string != "")
				{
					text = @string;
				}
			}
		}
		if (text != "")
		{
			return text;
		}
		string equipmentSkinMat = InventoryUtils.GetEquipmentSkinMat(hat_.item_name, body_.item_name);
		if (equipmentSkinMat != "")
		{
			return equipmentSkinMat;
		}
		return base_skin_material;
	}

	public void UpdateSkinMaterial()
	{
		string currSkin = GetCurrSkin();
		if (currSkin != prev_applied_skin)
		{
			if (currSkin != "")
			{
				myCreatureModel.ApplySpecialMaterial(MobControl.Instance.GetSkinMaterialByName(currSkin));
			}
			else
			{
				ReplaceCreatureModel(myCreatureModel.GetComponent<LiteModel>().original.creatures_that_made_me, myCreatureModel.GetComponent<LiteModel>().model_context);
			}
			prev_applied_skin = currSkin;
		}
	}

	public void ReCalcAttackSpeed()
	{
		float num = -1f;
		foreach (DurationEffect duration_effect in GetComponent<PerkReceiver>().duration_effects)
		{
			if (duration_effect.time_remaining > 0f)
			{
				float @float = duration_effect.GetFloat("Attack Speed", "%");
				if (@float != -1f)
				{
					if (@float == 0f)
					{
						num = 0f;
					}
					else if (num < @float)
					{
						num = @float;
					}
				}
			}
		}
		perk_attack_speed_mod = ((num == -1f) ? 1f : ((num != 0f) ? (1f / num * 100f) : 100f));
		if (is_local_mob)
		{
			GetComponent<CreatureBrain>().attack_cooldown = 0;
		}
	}

	public void SetMoveTo(Vector3 position)
	{
		reached_desired_location = false;
		cached_move_to = position;
		SpotterLookAt(position);
	}

	public void CancelMoveto()
	{
		if (!AtDestination())
		{
			Vector3 normalized = (cached_move_to - base.transform.position).normalized;
			SetMoveTo(base.transform.position + normalized * 0.75f);
		}
	}

	public Vector3 GetMoveTo()
	{
		return cached_move_to;
	}

	public static void SmoothShiftPosition(Vector3 move_to, GameObject to_shift, float final_speed)
	{
		float num = Vector3.Distance(new Vector3(move_to.x, 0f, move_to.z), new Vector3(to_shift.transform.position.x, 0f, to_shift.transform.position.z));
		Vector3 normalized = (move_to - to_shift.transform.position).normalized;
		float num2 = 1f / (1f + Mathf.Pow(2.7182817f, 0f - (num * 8f - 4f)));
		if (num > 0.05f)
		{
			to_shift.transform.position += new Vector3(normalized.x, 0f, normalized.z) * (num2 * final_speed);
		}
	}

	private bool ShouldPlayStepSfx()
	{
		if (base.gameObject == GameController.Instance.player)
		{
			return true;
		}
		if (!IsBig())
		{
			return false;
		}
		if (base.gameObject == GameController.Instance.nearest_giant)
		{
			return true;
		}
		if (GameController.Instance.nearest_giant != null && Vector3.Distance(GameController.Instance.nearest_giant.transform.position, GameController.Instance.prev_player_pos) <= Vector3.Distance(base.transform.position, GameController.Instance.prev_player_pos))
		{
			return false;
		}
		GameController.Instance.nearest_giant = base.gameObject;
		return true;
	}

	public void SpotterLookAt(Vector3 look_at)
	{
		spotter.position = base.transform.position;
		Vector3 vector = new Vector3(look_at.x, base.transform.position.y, look_at.z);
		if (!(Vector3.Distance(vector, spotter.position) < 0.2f))
		{
			spotter.rotation = Quaternion.LookRotation((vector - spotter.position).normalized);
		}
	}

	public void SnapSpotterRotation(Quaternion Q)
	{
		spotter.rotation = Q;
	}

	public void RedrawLevelDisplay()
	{
		if (WindowControl.Instance.ShouldRecreateOverheads())
		{
			if (levelDisplay != null)
			{
				UnityEngine.Object.Destroy(levelDisplay);
			}
			levelDisplay = UnityEngine.Object.Instantiate(GameController.Instance.type_creatureLevelDisplay);
			levelDisplay.transform.SetParent(WindowControl.Instance.overheads_folder.transform);
			levelDisplay.transform.SetAsFirstSibling();
			levelDisplay.transform.localPosition = Vector3.zero;
			levelDisplay.transform.localScale = Vector3.one;
			levelDisplay.transform.localRotation = Quaternion.identity;
			((RectTransform)levelDisplay.transform).anchoredPosition = Vector2.one * 999f;
			GameplayGUIControl.Instance.destroy_on_hide_GUI.Add(levelDisplay);
			RedrawLevelText();
			RedrawCreatureText();
			RedrawIcon(icon_id);
		}
	}

	public void AssignOverheadName(string creature_name, Color creature_name_col)
	{
		this.creature_name = creature_name;
		creature_type_col = creature_name_col;
	}

	public void RedrawIcon(int draw_icon)
	{
		if (levelDisplay != null)
		{
			Sprite sprite = null;
			if (draw_icon >= 0 && draw_icon < DevBuildControl.Instance.overhead_logos.Length)
			{
				sprite = DevBuildControl.Instance.overhead_logos[draw_icon];
			}
			levelDisplay.transform.Find("scale").Find("StateDisplay").GetComponent<UnityEngine.UI.Image>().sprite = sprite;
		}
	}

	public void RedrawCreatureText()
	{
		if (levelDisplay != null)
		{
			TMPro.TextMeshProUGUI component = levelDisplay.transform.Find("scale").Find("creature-type").GetComponent<TMPro.TextMeshProUGUI>();
			component.text = creature_name;
			component.color = creature_type_col;
		}
	}

	public void RedrawLevelText()
	{
		if (!(levelDisplay == null))
		{
			levelDisplay.transform.Find("scale").Find("level").GetComponent<TMPro.TextMeshProUGUI>().text = "LVL " + level;
		}
	}

	public void ReEnable()
	{
		if (regen_health_t != null)
		{
			StopCoroutine(regen_health_t);
			regen_health_t = null;
		}
		regen_health_t = RegenHealth();
		StartCoroutine(regen_health_t);
	}

	public void StartRegenHealth()
	{
		if (regen_health_t != null)
		{
			StopCoroutine(regen_health_t);
			regen_health_t = null;
		}
		regen_health_t = RegenHealth();
		StartCoroutine(regen_health_t);
	}

	private IEnumerator RegenHealth()
	{
		while (true)
		{
			float health_before = GetComponent<Combatant>().hp;
			yield return new WaitForSeconds(5.5f);
			float hp = GetComponent<Combatant>().hp;
			if (hp == health_before && hp < (float)GetComponent<Combatant>().HP_max && !GetComponent<Combatant>().is_dead)
			{
				GetComponent<Combatant>().IncreaseHp(GetComponent<SharedCreature>().hp_regen);
			}
		}
	}


	public Vector3 TorsoPosition()
	{
		return myCreatureModel.GetLimbWorldPosition(0);
	}


	public void AttemptHit()
	{
		if (GetComponent<CreatureBrain>().CloseEnoughToStrike())
		{
			CombatControl.Instance.CalculateHitLocally(base.gameObject);
		}
	}


	public void AttemptBonusHit()
	{
		if (GetComponent<CreatureBrain>().CloseEnoughToStrike())
		{
			CombatControl.Instance.BonusHitLocally(base.gameObject);
		}
	}


	public void PlayMeleeWeaponSlashHitAudio()
	{
		MeleeWeaponSoundEffectHolder holder = GetHeldMeleeWeaponSoundEffectHolder();
		if (!(holder == null) && !(holder.slash_hit == null))
		{
			PlayHeldMeleeWeaponClip(holder.slash_hit, 0f, "MeleeSlashHitAudio");
		}
	}


	private void LaunchRangedWeaponProjectile()
	{
		GameObject main_target = GetComponent<CreatureBrain>().main_target;
		if (!(main_target == null))
		{
			InventoryItem inventoryItem = new InventoryItem(hand_.item_name, hand_.GetExtraDataCopy());
			LaunchSingleRangedWeaponProjectile(inventoryItem, main_target, false);
			if (ShouldFireBonusRangedProjectiles(inventoryItem.item_name))
			{
				StartCoroutine(FireDelayedBonusRangedProjectiles(inventoryItem, main_target));
			}
		}
	}


	private IEnumerator FireDelayedBonusRangedProjectiles(InventoryItem ranged_weapon, GameObject target)
	{
		for (int i = 0; i < 3; i++)
		{
			yield return new WaitForSeconds(0.075f);
			if (target == null || base.gameObject == null)
			{
				break;
			}
			Combatant component = GetComponent<Combatant>();
			if (component == null || component.is_dead)
			{
				break;
			}
			LaunchSingleRangedWeaponProjectile(ranged_weapon, target, true);
		}
	}


	private bool ShouldFireBonusRangedProjectiles(string item_name)
	{
		return item_name == "Dark MachineGun" || item_name == "Ice MachineGun";
	}


	private void LaunchSingleRangedWeaponProjectile(InventoryItem ranged_weapon, GameObject target, bool bonus_hit_only)
	{
		if (ranged_weapon == null || target == null)
		{
			return;
		}
		if (!bonus_hit_only)
		{
			PlayHeldWeaponAttackAudio();
		}
		Vector3 position = TorsoPosition();
		Quaternion rotation = base.transform.rotation;
		GameObject template = null;
		if (myCreatureModel != null && myCreatureModel.holding_obj_ != null)
		{
			Transform muzzle = FindMuzzleChild(myCreatureModel.holding_obj_.transform);
			if (muzzle != null)
			{
				position = muzzle.position;
				rotation = muzzle.rotation;
			}
			Transform projectile = FindProjectileChild(myCreatureModel.holding_obj_.transform);
			if (projectile != null)
			{
				template = projectile.gameObject;
				if (muzzle == null)
				{
					position = projectile.position;
					rotation = projectile.rotation;
				}
			}
			else
			{
				template = myCreatureModel.holding_obj_;
				if (muzzle == null)
				{
					position = myCreatureModel.holding_obj_.transform.position;
					rotation = myCreatureModel.holding_obj_.transform.rotation;
				}
			}
		}
		if (UsesInstantLaserRangedWeapon(ranged_weapon.item_name))
		{
			bool use_bonus_variance = bonus_hit_only && ShouldFireBonusRangedProjectiles(ranged_weapon.item_name);
			Vector3 rangedProjectileTargetPosition = GetRangedProjectileTargetPosition(target, use_bonus_variance);
			FireInstantLaserRangedWeapon(ranged_weapon, target, position, rangedProjectileTargetPosition, bonus_hit_only);
		}
		else if (template != null)
		{
			GameObject source_root = ((myCreatureModel != null) ? myCreatureModel.holding_obj_ : template);
			GameObject gameObject = CreateProjectileInstanceWithRetainedPaint(source_root, template, position, rotation);
			gameObject = CreateCenteredRangedProjectileRoot(gameObject, position, rotation, ranged_weapon.item_name);
			FinalizeRangedProjectileLaunch(gameObject, ranged_weapon, target, bonus_hit_only);
		}
		else
		{
			GameObject owner = base.gameObject;
			ResourceControl.Instance.AsyncInstantiateEquipment(inventory_ctr.Instance.GetItemWorldObjPath(ranged_weapon.item_name), delegate(GameObject weapon_instance)
			{
				LaunchRangedProjectileFromModel(weapon_instance, owner, target, ranged_weapon, bonus_hit_only);
			});
		}
	}


	private bool UsesInstantLaserRangedWeapon(string item_name)
	{
		return item_name == "Ancient Sniper" || item_name == "Dark Sniper";
	}


	private void FireInstantLaserRangedWeapon(InventoryItem ranged_weapon, GameObject target, Vector3 muzzle_position, Vector3 target_position, bool bonus_hit_only)
	{
		Color rangedProjectileSlashColor = GetRangedProjectileSlashColor(ranged_weapon.item_name);
		GameObject gameObject = new GameObject("InstantLaserEffect");
		gameObject.transform.position = muzzle_position;
		InstantLaserEffect instantLaserEffect = gameObject.AddComponent<InstantLaserEffect>();
		Color inner_color = new Color(rangedProjectileSlashColor.r + (1f - rangedProjectileSlashColor.r) * 0.5f, rangedProjectileSlashColor.g + (1f - rangedProjectileSlashColor.g) * 0.5f, rangedProjectileSlashColor.b + (1f - rangedProjectileSlashColor.b) * 0.5f, rangedProjectileSlashColor.a);
		instantLaserEffect.Init(muzzle_position, target_position, rangedProjectileSlashColor, inner_color);
		if (bonus_hit_only)
		{
			CombatControl.Instance.BonusHitLocally(base.gameObject, target);
		}
		else
		{
			CombatControl.Instance.CalculateHitLocally(base.gameObject, target);
		}
	}


	private GameObject CreateProjectileInstanceWithRetainedPaint(GameObject source_root, GameObject projectile_template, Vector3 projectile_pos, Quaternion projectile_rot)
	{
		if (projectile_template == null)
		{
			return null;
		}
		if (source_root != null && source_root != projectile_template)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(source_root);
			CopyProjectilePaintableState(source_root, gameObject);
			Transform transform = FindProjectileChild(gameObject.transform);
			if (transform == null)
			{
				gameObject.transform.position = projectile_pos;
				gameObject.transform.rotation = projectile_rot;
				return gameObject;
			}
			GameObject gameObject2 = transform.gameObject;
			gameObject2.transform.SetParent(null, true);
			gameObject2.transform.position = projectile_pos;
			gameObject2.transform.rotation = projectile_rot;
			UnityEngine.Object.Destroy(gameObject);
			return gameObject2;
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(projectile_template);
		gameObject3.transform.position = projectile_pos;
		gameObject3.transform.rotation = projectile_rot;
		CopyProjectilePaintableState(projectile_template, gameObject3);
		return gameObject3;
	}


	private void CopyProjectilePaintableState(GameObject source, GameObject clone)
	{
		if (!(source == null) && !(clone == null))
		{
			PaintableObject[] componentsInChildren = source.GetComponentsInChildren<PaintableObject>(true);
			PaintableObject[] componentsInChildren2 = clone.GetComponentsInChildren<PaintableObject>(true);
			int num = Mathf.Min(componentsInChildren.Length, componentsInChildren2.Length);
			for (int i = 0; i < num; i++)
			{
				componentsInChildren2[i].CopyLastRendererColorizationFrom(componentsInChildren[i]);
			}
		}
	}


	private void FinalizeRangedProjectileLaunch(GameObject projectile_root, InventoryItem ranged_weapon, GameObject target, bool bonus_hit_only)
	{
		if (projectile_root == null || ranged_weapon == null || target == null)
		{
			return;
		}
		RangedWeaponProjectile rangedWeaponProjectile = projectile_root.GetComponent<RangedWeaponProjectile>();
		if (rangedWeaponProjectile == null)
		{
			rangedWeaponProjectile = projectile_root.AddComponent<RangedWeaponProjectile>();
		}
		bool flag = bonus_hit_only && ShouldFireBonusRangedProjectiles(ranged_weapon.item_name);
		Vector3 rangedProjectileTargetPosition = GetRangedProjectileTargetPosition(target, flag);
		rangedWeaponProjectile.SetBonusHitOnly(bonus_hit_only);
		rangedWeaponProjectile.SetTrackTargetPosition(!flag);
		rangedWeaponProjectile.SetSpawnExplosionOnHit(ShouldSpawnExplosionOnHit(ranged_weapon.item_name));
		rangedWeaponProjectile.SetExplosionSizeOnHit(Mathf.Max(GetExplosionSizeOnHit(ranged_weapon.item_name), 0f));
		if (ShouldSpawnExplosionOnHit(ranged_weapon.item_name))
		{
			rangedWeaponProjectile.SetExplosionColorOverride(GetRangedProjectileSlashColor(ranged_weapon.item_name));
		}
		ApplyRangedProjectileFlightTweaks(rangedWeaponProjectile, ranged_weapon.item_name);
		TryEnableRangedProjectileSlashEffect(projectile_root, ranged_weapon, rangedWeaponProjectile);
		rangedWeaponProjectile.ShootAt(inventory_ctr.Instance.GetRangedWeaponProjectileSpeed(ranged_weapon), rangedProjectileTargetPosition, target, base.gameObject);
	}


	private bool ShouldSpawnExplosionOnHit(string item_name)
	{
		return item_name == "Ancient Bazooka" || item_name == "Spirit Bazooka";
	}


	private float GetExplosionSizeOnHit(string item_name)
	{
		if (item_name == "Ancient Bazooka" || item_name == "Spirit Bazooka")
		{
			return 1.5f;
		}
		return 1f;
	}


	private Vector3 GetRangedProjectileTargetPosition(GameObject target, bool use_bonus_variance)
	{
		if (target == null)
		{
			return Vector3.zero;
		}
		Vector3 position = target.transform.position;
		if (use_bonus_variance)
		{
			position += UnityEngine.Random.insideUnitSphere * 0.5f;
		}
		return position;
	}


	private void PlayRangedWeaponFireAudio()
	{
		AudioSource heldWeaponAudioSource = GetHeldWeaponAudioSource();
		if (!(heldWeaponAudioSource == null) && !(heldWeaponAudioSource.clip == null))
		{
			heldWeaponAudioSource.pitch = UnityEngine.Random.Range(0.85f, 1.15f);
			heldWeaponAudioSource.PlayOneShot(heldWeaponAudioSource.clip, heldWeaponAudioSource.volume * AudioControl.Instance.general_sfx_volume);
		}
	}


	private void PlayMeleeWeaponSlashStartAudio()
	{
		MeleeWeaponSoundEffectHolder holder = GetHeldMeleeWeaponSoundEffectHolder();
		if (!(holder == null) && !(holder.slash_start == null))
		{
			PlayHeldMeleeWeaponClip(holder.slash_start, Mathf.Max(holder.slash_start_delay, 0f), "MeleeSlashStartAudio");
		}
	}


	private void PlayHeldWeaponAttackAudio()
	{
		AudioSource heldWeaponAudioSource = GetHeldWeaponAudioSource();
		if (!(heldWeaponAudioSource == null) && !(heldWeaponAudioSource.clip == null))
		{
			heldWeaponAudioSource.pitch = UnityEngine.Random.Range(0.85f, 1.15f);
			heldWeaponAudioSource.PlayOneShot(heldWeaponAudioSource.clip, heldWeaponAudioSource.volume * AudioControl.Instance.general_sfx_volume);
		}
	}


	private void PlayHeldMeleeWeaponClip(AudioClip clip, float delay, string source_name)
	{
		AudioSource heldMeleeWeaponAudioSource = GetHeldMeleeWeaponAudioSource(source_name);
		if (!(heldMeleeWeaponAudioSource == null) && !(clip == null))
		{
			heldMeleeWeaponAudioSource.Stop();
			heldMeleeWeaponAudioSource.clip = clip;
			heldMeleeWeaponAudioSource.volume = AudioControl.Instance.general_sfx_volume;
			heldMeleeWeaponAudioSource.pitch = UnityEngine.Random.Range(0.85f, 1.15f);
			if (delay > 0f)
			{
				heldMeleeWeaponAudioSource.PlayDelayed(delay);
			}
			else
			{
				heldMeleeWeaponAudioSource.Play();
			}
		}
	}


	private AudioSource GetHeldWeaponAudioSource()
	{
		if (myCreatureModel == null || myCreatureModel.holding_obj_ == null)
		{
			return null;
		}
		AudioSource component = myCreatureModel.holding_obj_.GetComponent<AudioSource>();
		if (component == null)
		{
			component = myCreatureModel.holding_obj_.GetComponentInChildren<AudioSource>(true);
		}
		return component;
	}


	private AudioSource GetHeldMeleeWeaponAudioSource(string source_name)
	{
		MeleeWeaponSoundEffectHolder holder = GetHeldMeleeWeaponSoundEffectHolder();
		if (holder == null)
		{
			return null;
		}
		Transform transform = holder.transform.Find(source_name);
		AudioSource audioSource = ((transform != null) ? transform.GetComponent<AudioSource>() : null);
		if (audioSource != null)
		{
			return audioSource;
		}
		GameObject gameObject = new GameObject(source_name);
		gameObject.transform.SetParent(holder.transform, false);
		audioSource = gameObject.AddComponent<AudioSource>();
		audioSource.playOnAwake = false;
		audioSource.volume = 1f;
		audioSource.pitch = 1f;
		return audioSource;
	}


	private MeleeWeaponSoundEffectHolder GetHeldMeleeWeaponSoundEffectHolder()
	{
		if (myCreatureModel == null || myCreatureModel.holding_obj_ == null)
		{
			return null;
		}
		MeleeWeaponSoundEffectHolder component = myCreatureModel.holding_obj_.GetComponent<MeleeWeaponSoundEffectHolder>();
		if (component == null)
		{
			component = myCreatureModel.holding_obj_.GetComponentInChildren<MeleeWeaponSoundEffectHolder>(true);
		}
		return component;
	}


	private GameObject CreateCenteredRangedProjectileRoot(GameObject projectile_model_instance, Vector3 projectile_pos, Quaternion projectile_rot, string item_name)
	{
		if (projectile_model_instance == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject(projectile_model_instance.name + "_flight");
		gameObject.transform.position = projectile_pos;
		gameObject.transform.rotation = projectile_rot;
		gameObject.transform.localScale = Vector3.one;
		projectile_model_instance.transform.SetParent(gameObject.transform, true);
		ApplyRangedProjectileModelRotationTweaks(projectile_model_instance.transform, item_name);
		CenterProjectileModelOnRoot(projectile_model_instance, gameObject.transform);
		return gameObject;
	}


	private void ApplyRangedProjectileModelRotationTweaks(Transform projectile_model_transform, string item_name)
	{
		if (!(projectile_model_transform == null) && inventory_ctr.Instance.IsBoomerangRangedWeapon(item_name))
		{
			projectile_model_transform.Rotate(Vector3.forward, 90f, Space.Self);
		}
	}


	private void ApplyRangedProjectileFlightTweaks(RangedWeaponProjectile projectile, string item_name)
	{
		if (!(projectile == null))
		{
			bool flag = inventory_ctr.Instance.IsBoomerangRangedWeapon(item_name);
			projectile.SetYawSpinSpeed(flag ? 1440f : 0f);
			projectile.SetReturnToAttacker(flag);
		}
	}


	private void CenterProjectileModelOnRoot(GameObject projectile_model_instance, Transform projectile_root)
	{
		if (projectile_model_instance == null || projectile_root == null)
		{
			return;
		}
		Renderer[] componentsInChildren = projectile_model_instance.GetComponentsInChildren<Renderer>(true);
		bool flag = false;
		Bounds bounds = default(Bounds);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Renderer renderer = componentsInChildren[i];
			if (renderer != null && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer))
			{
				if (flag)
				{
					bounds.Encapsulate(renderer.bounds);
					continue;
				}
				bounds = renderer.bounds;
				flag = true;
			}
		}
		if (flag)
		{
			Vector3 vector = projectile_root.position - bounds.center;
			projectile_model_instance.transform.position += vector;
		}
	}


	private void TryEnableRangedProjectileSlashEffect(GameObject projectile_instance, InventoryItem ranged_weapon, RangedWeaponProjectile projectile)
	{
		if (projectile_instance == null || ranged_weapon == null || projectile == null)
		{
			return;
		}
		SlashEffect slashEffect = projectile_instance.GetComponent<SlashEffect>();
		if (slashEffect == null)
		{
			slashEffect = projectile_instance.GetComponentInChildren<SlashEffect>(true);
		}
		TrailEffect trailEffect = projectile_instance.GetComponent<TrailEffect>();
		if (trailEffect == null)
		{
			trailEffect = projectile_instance.GetComponentInChildren<TrailEffect>(true);
		}
		if (!(slashEffect == null) || !(trailEffect == null))
		{
			projectile.EnableSlashEffect(GetRangedProjectileSlashColor(ranged_weapon.item_name));
		}
	}


	private Color GetRangedProjectileSlashColor(string item_name)
	{
		if (AttackAnimationControl.Instance == null)
		{
			return Color.white;
		}
		switch (item_name)
		{
		case "Metal Boomerang":
		case "Metal Slingshot":
			return AttackAnimationControl.Instance.col_slash_metal;
		case "Uranium Flintlock":
		case "Uranium Crossbow":
			return AttackAnimationControl.Instance.col_slash_uranium;
		case "Magma Musket":
		case "Magma Flintlock":
			return AttackAnimationControl.Instance.col_slash_magma;
		case "Ice MachineGun":
		case "Ice Musket":
			return AttackAnimationControl.Instance.col_slash_ice;
		case "Titanium Boomerang":
		case "Titanium Bow":
			return AttackAnimationControl.Instance.col_slash_titanium;
		case "Gold Bow":
		case "Gold Crossbow":
			return AttackAnimationControl.Instance.col_slash_gold;
		case "Spirit Bazooka":
			return AttackAnimationControl.Instance.col_slash_spirit;
		case "Ancient Bazooka":
		case "Ancient Sniper":
			return AttackAnimationControl.Instance.col_slash_ancient;
		case "Dark MachineGun":
		case "Dark Sniper":
			return AttackAnimationControl.Instance.col_slash_dark;
		default:
			return AttackAnimationControl.Instance.col_slash_default;
		}
	}


	private Transform FindProjectileChild(Transform root)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i] != root && componentsInChildren[i].name == "projectile")
			{
				return componentsInChildren[i];
			}
		}
		return null;
	}


	private Transform FindMuzzleChild(Transform root)
	{
		Transform[] componentsInChildren = root.GetComponentsInChildren<Transform>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (componentsInChildren[i] != root && componentsInChildren[i].name == "muzzle")
			{
				return componentsInChildren[i];
			}
		}
		return null;
	}


	public void OnAttackAnimationComplete()
	{
		attack_anm_playing = false;
		if (myCreatureModel != null)
		{
			myCreatureModel.StartAnimation(0);
		}
		isMoving = false;
	}


	public void ReCalcWalkSpeedMod_()
	{
		float num = -1f;
		foreach (DurationEffect duration_effect in GetComponent<PerkReceiver>().duration_effects)
		{
			if (duration_effect.time_remaining > 0f)
			{
				float @float = duration_effect.GetFloat("Walk Speed", "%");
				if (@float != -1f)
				{
					if (@float == 0f)
					{
						num = 0f;
					}
					else if (num < @float)
					{
						num = @float;
					}
				}
			}
		}
		perk_speed_mod_ = ((num == -1f) ? (-1f) : (num * 0.01f));
	}

	private void LaunchRangedProjectileFromModel(GameObject weapon_instance, GameObject owner, GameObject target, InventoryItem ranged_weapon, bool bonus_hit_only)
	{
		if (weapon_instance == null)
		{
			return;
		}
		if (owner == null || target == null)
		{
			UnityEngine.Object.Destroy(weapon_instance);
			return;
		}
		weapon_instance.transform.position = TorsoPosition();
		weapon_instance.transform.rotation = base.transform.rotation;
		SharedCreature component = owner.GetComponent<SharedCreature>();
		Vector3 position = weapon_instance.transform.position;
		Quaternion rotation = weapon_instance.transform.rotation;
		Transform transform = null;
		if (component != null)
		{
			transform = component.FindMuzzleChild(weapon_instance.transform);
		}
		if (transform != null)
		{
			position = transform.position;
			rotation = transform.rotation;
		}
		PaintableObject component2 = weapon_instance.GetComponent<PaintableObject>();
		if (component2 != null)
		{
			component2.Colorize(inventory_ctr.Instance.GetPaintFromItemOrUseDefault(ranged_weapon), inventory_ctr.Instance.GetStampFromItem(ranged_weapon), inventory_ctr.Instance.GetLayoutItemFromItem(ranged_weapon.item_name), ranged_weapon.item_name, true);
		}
		Transform transform2 = FindProjectileChild(weapon_instance.transform);
		GameObject gameObject = weapon_instance;
		if (transform2 != null)
		{
			gameObject = CreateProjectileInstanceWithRetainedPaint(weapon_instance, transform2.gameObject, position, rotation);
			UnityEngine.Object.Destroy(weapon_instance);
		}
		gameObject = CreateCenteredRangedProjectileRoot(gameObject, position, rotation, ranged_weapon.item_name);
		if (component != null)
		{
			component.FinalizeRangedProjectileLaunch(gameObject, ranged_weapon, target, bonus_hit_only);
		}
	}
}
