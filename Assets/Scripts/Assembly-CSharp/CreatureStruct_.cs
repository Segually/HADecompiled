using System.Collections.Generic;
using UnityEngine;

public class CreatureStruct_
{
	public string combat_name;

	public List<string> creatures;

	public int critterLevel;

	public float critterSize;

	public SharedCreature.brain_type_t brain_type;

	public float walk_speed_;

	public int hp_regen;

	public int hp_max;

	public int hp_curr;

	public float ai_lockon_range;

	public float wander_dist;

	public InventoryItem hat_;

	public InventoryItem body_;

	public InventoryItem hand_;

	public string creature_name;

	public int respawn_seconds;

	public string skin_mat;

	public InventoryItem original_element_item;

	public int original_element_rot;

	public int icon_id;

	public string original_element_zone;

	public int original_element_chunkX;

	public int original_element_chunkZ;

	public int original_element_innerX;

	public int original_element_innerZ;

	public int spawn_offset_x;

	public int spawn_offset_z;

	public string perk_cast;

	public static int DEFAULT_CRITTER_SIZE = -1;

	public static SharedCreature.brain_type_t DEFAULT_BRAIN_TYPE = (SharedCreature.brain_type_t)8;

	public static float DEFAULT_CREATURE_WALK_SPEED = -1f;

	public static int DEFAULT_HP_REGEN = -1;

	public static int DEFAULT_HP_MAX = -1;

	public static int DEFAULT_HP_CURR = -1;

	public static float DEFAULT_AI_LOCKON = 3.8f;

	public static float DEFAULT_WANDER_DIST = 5f;

	public static int DEFAULT_RESPAWN_SECONDS = 60;

	public static int DEFAULT_ICON_ID = -1;

	public CreatureStruct_(string combat_name, List<string> creatures, int critterLevel_, float critterSize_, SharedCreature.brain_type_t brain_type, float walk_speed_, int hp_regen_, int hp_max_, int hp_curr_, float ai_lockon_range_, float wander_dist_, InventoryItem hat_, InventoryItem body_, InventoryItem hand_, string creature_name_, int respawn_seconds_, string skin_mat_, InventoryItem original_element_item_, int original_element_rot_, int icon_id_, string original_element_zone, int original_element_chunkX, int original_element_chunkZ, int original_element_innerX, int original_element_innerZ, int spawn_offset_x, int spawn_offset_z, string perk_cast)
	{
		this.combat_name = combat_name;
		this.creatures = creatures;
		critterLevel = critterLevel_;
		critterSize = critterSize_;
		this.brain_type = brain_type;
		this.walk_speed_ = walk_speed_;
		hp_regen = hp_regen_;
		hp_max = hp_max_;
		hp_curr = hp_curr_;
		ai_lockon_range = ai_lockon_range_;
		wander_dist = wander_dist_;
		this.hat_ = hat_;
		this.body_ = body_;
		this.hand_ = hand_;
		creature_name = creature_name_;
		respawn_seconds = respawn_seconds_;
		skin_mat = skin_mat_;
		original_element_item = original_element_item_;
		original_element_rot = original_element_rot_;
		icon_id = icon_id_;
		this.original_element_zone = original_element_zone;
		this.original_element_chunkX = original_element_chunkX;
		this.original_element_chunkZ = original_element_chunkZ;
		this.original_element_innerX = original_element_innerX;
		this.original_element_innerZ = original_element_innerZ;
		this.spawn_offset_x = spawn_offset_x;
		this.spawn_offset_z = spawn_offset_z;
		this.perk_cast = perk_cast;
		float curr_depth = 9999f;
		if (GameController.Instance != null)
		{
			curr_depth = GameController.Instance.DepthAt(new Vector3((float)(original_element_chunkX * 10 + original_element_innerX + spawn_offset_x) + 0.5f, 1.5f, (float)(original_element_chunkZ * 10 + original_element_innerZ + spawn_offset_z) + 0.5f));
		}
		ProcessDefaults(curr_depth);
	}

	private void ProcessDefaults(float curr_depth)
	{
		if (critterSize == (float)DEFAULT_CRITTER_SIZE)
		{
			critterSize = MobControl.Instance.GetCritterSize(critterLevel, curr_depth);
		}
		if (brain_type == DEFAULT_BRAIN_TYPE)
		{
			brain_type = MobControl.Instance.DetermineCreatureBrain(critterLevel, curr_depth);
		}
		if (walk_speed_ == DEFAULT_CREATURE_WALK_SPEED)
		{
			int num = critterLevel - GameController.Instance.playerLevel;
			if (num < 1)
			{
				walk_speed_ = MovementInteractionControl.creature_walk_speed_BASE;
			}
			else
			{
				walk_speed_ = Mathf.Lerp(MovementInteractionControl.creature_walk_speed_BASE, MovementInteractionControl.creature_walk_speed_BASE * 1.05435f, (float)num / 15f);
			}
		}
		if (hp_max == DEFAULT_HP_MAX)
		{
			hp_max = CombatControl.GetHpMaxMob(critterLevel);
		}
		if (hp_regen == DEFAULT_HP_REGEN)
		{
			hp_regen = CombatControl.GetHpRegenMob(hp_max);
		}
		if (hp_curr == DEFAULT_HP_CURR)
		{
			hp_curr = hp_max;
		}
		if (icon_id == DEFAULT_ICON_ID)
		{
			switch ((int)brain_type)
			{
			case 3:
			case 11:
			case 12:
				icon_id = 7;
				break;
			case 4:
				icon_id = 5;
				break;
			case 5:
				icon_id = 6;
				break;
			case 7:
				icon_id = 8;
				break;
			case 10:
				icon_id = 9;
				break;
			}
		}
	}

	private static string BuildCombatName(string zone, int chunkX, int chunkZ, int innerX, int innerZ)
	{
		return zone + "," + chunkX + "," + chunkZ + "," + innerX + "," + innerZ;
	}

	private static string BuildSpawnedCombatName(ChunkData chunk_data, int innerX, int innerZ)
	{
		int chunkX = chunk_data.X;
		int chunkZ = chunk_data.Z;
		if (innerX >= 10)
		{
			innerX -= 10;
			chunkX++;
		}
		else if (innerX < 0)
		{
			innerX += 10;
			chunkX--;
		}
		if (innerZ >= 10)
		{
			innerZ -= 10;
			chunkZ++;
		}
		else if (innerZ < 0)
		{
			innerZ += 10;
			chunkZ--;
		}
		return BuildCombatName(chunk_data.zone, chunkX, chunkZ, innerX, innerZ);
	}

	public static CreatureStruct_ GenerateNewWildMob(ChunkData chunk_data, int innerX, int innerZ, float size, float level_mod, InventoryItem item, int rot)
	{
		List<string> creatures = new List<string>();
		creatures.Add(chunk_data.biome_mobA);
		creatures.Add(chunk_data.biome_mobB);
		string combat_name = BuildCombatName(chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ);
		float curr_depth = GameController.Instance.DepthAt(new Vector3((float)(chunk_data.X * 10) + (float)innerX + 0.5f, 1.5f, (float)(chunk_data.Z * 10) + (float)innerZ + 0.5f));
		int wildCreatureLevel = MobControl.Instance.GetWildCreatureLevel(level_mod, curr_depth);
		return new CreatureStruct_(combat_name, creatures, wildCreatureLevel, size, DEFAULT_BRAIN_TYPE, DEFAULT_CREATURE_WALK_SPEED, DEFAULT_HP_REGEN, DEFAULT_HP_MAX, DEFAULT_HP_CURR, DEFAULT_AI_LOCKON, DEFAULT_WANDER_DIST, new InventoryItem(""), new InventoryItem(""), new InventoryItem(""), "[TRANSLATE]", DEFAULT_RESPAWN_SECONDS, "", item, rot, DEFAULT_ICON_ID, chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ, 0, 0, "");
	}

	public static CreatureStruct_ GenerateNestMob(ChunkData chunk_data, int innerX, int innerZ, InventoryItem item, int rot)
	{
		string biome_mobA = chunk_data.biome_mobA;
		List<string> creatures = new List<string>();
		creatures.Add(biome_mobA);
		creatures.Add(biome_mobA);
		string combat_name = BuildCombatName(chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ);
		float curr_depth = GameController.Instance.DepthAt(new Vector3((float)(chunk_data.X * 10) + (float)innerX + 0.5f, 1.5f, (float)(chunk_data.Z * 10) + (float)innerZ + 0.5f));
		int wildCreatureLevel = MobControl.Instance.GetWildCreatureLevel(2f, curr_depth);
		return new CreatureStruct_(combat_name, creatures, wildCreatureLevel, 2f, SharedCreature.brain_type_t.neutral, MovementInteractionControl.creature_walk_speed_BIG_MOMMA, DEFAULT_HP_REGEN, DEFAULT_HP_MAX, DEFAULT_HP_CURR, 0.5f, 0f, new InventoryItem(""), new InventoryItem(""), new InventoryItem(""), "Big-Momma " + biome_mobA, 7200, "", item, rot, DEFAULT_ICON_ID, chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ, 0, 0, "");
	}

	public static CreatureStruct_ GenerateCompanionGhost(InventoryItem companion_item, InventoryItem original_item, ChunkData chunk_data, int rot, int innerX, int innerZ, int spawn_offset_x, int spawn_offset_z)
	{
		List<string> creatures = new List<string>();
		creatures.Add(companion_item.GetString("creature_A"));
		creatures.Add(companion_item.GetString("creature_B"));
		ItemCountPair[] itemListFromItem = ChunkControl.Instance.GetItemListFromItem("pockets", companion_item);
		string combat_name = BuildSpawnedCombatName(chunk_data, spawn_offset_x + innerX, spawn_offset_z + innerZ);
		int @long = companion_item.GetLong("level");
		return new CreatureStruct_(combat_name, creatures, @long, 1f, SharedCreature.brain_type_t.ghost, DEFAULT_CREATURE_WALK_SPEED, DEFAULT_HP_REGEN, DEFAULT_HP_MAX, DEFAULT_HP_CURR, DEFAULT_AI_LOCKON, 0f, itemListFromItem[3].item, itemListFromItem[8].item, itemListFromItem[13].item, companion_item.GetString("npc_display_name"), DEFAULT_RESPAWN_SECONDS, "Blue Glow", original_item, rot, DEFAULT_ICON_ID, chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ, spawn_offset_x, spawn_offset_z, "");
	}

	public static CreatureStruct_ GenerateHiveMob(ChunkData chunk_data, int innerX, int innerZ, string minicreature, InventoryItem item, int rot, int spawn_offset_x, int spawn_offset_z)
	{
		List<string> creatures = new List<string>();
		creatures.Add(minicreature);
		creatures.Add(minicreature);
		string combat_name = BuildSpawnedCombatName(chunk_data, spawn_offset_x + innerX, spawn_offset_z + innerZ);
		float curr_depth = GameController.Instance.DepthAt(new Vector3((float)innerX + (float)(chunk_data.X * 10) + 0.5f, 1.5f, (float)innerZ + (float)(chunk_data.Z * 10) + 0.5f));
		int wildCreatureLevel = MobControl.Instance.GetWildCreatureLevel(0.7f, curr_depth);
		return new CreatureStruct_(combat_name, creatures, wildCreatureLevel, 0.5f, SharedCreature.brain_type_t.aggressive, MovementInteractionControl.creature_walk_speed_BASE * 1.065f, DEFAULT_HP_REGEN, DEFAULT_HP_MAX, DEFAULT_HP_CURR, 2f, 1f, new InventoryItem(""), new InventoryItem(""), new InventoryItem(""), "[TRANSLATE]", 180, "", item, rot, DEFAULT_ICON_ID, chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ, spawn_offset_x, spawn_offset_z, "");
	}

	public static CreatureStruct_ GenerateGuardMob(ChunkData chunk_data, int innerX, int innerZ, string creatureA, string creatureB, InventoryItem hat, InventoryItem body, InventoryItem hand, string companion_name, int level, InventoryItem item, int rot)
	{
		List<string> creatures = new List<string>();
		creatures.Add(creatureA);
		creatures.Add(creatureB);
		string combat_name = BuildCombatName(chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ);
		return new CreatureStruct_(combat_name, creatures, level, 1f, SharedCreature.brain_type_t.guard, DEFAULT_CREATURE_WALK_SPEED, DEFAULT_HP_REGEN, DEFAULT_HP_MAX, DEFAULT_HP_CURR, 5f, 0f, hat, body, hand, companion_name, DEFAULT_RESPAWN_SECONDS, "", item, rot, DEFAULT_ICON_ID, chunk_data.zone, chunk_data.X, chunk_data.Z, innerX, innerZ, 0, 0, "");
	}
}
