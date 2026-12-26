using System.Collections.Generic;
using UnityEngine;

public class BanditCampInstance
{
	public string instance_name;

	public int biome_id;

	public string template = "";

	public int instance_rot;

	public float instance_depth;

	public bool flag_destroyed;

	public bool is_debug_data;

	private Dictionary<string, string> bandit_camp_data = new Dictionary<string, string>();

	public void ClearBanditCampData()
	{
		bandit_camp_data.Clear();
	}

	public BanditCampInstance(string instance_name, int biome_id, string template, int instance_rot, float instance_depth, bool flag_destroyed, bool is_debug_data)
	{
		this.instance_name = instance_name;
		this.biome_id = biome_id;
		this.template = template;
		this.instance_rot = instance_rot;
		this.instance_depth = instance_depth;
		this.flag_destroyed = flag_destroyed;
		this.is_debug_data = is_debug_data;
	}

	public static BanditCampInstance LoadFromDisk(string instance_name)
	{
		string filename = "bandit-camp-instance(" + instance_name + ")";
		short slotShort = PlayerData.Instance.GetSlotShort("biome_id", filename);
		string slotString = PlayerData.Instance.GetSlotString("template", filename);
		short slotShort2 = PlayerData.Instance.GetSlotShort("instance_rot", filename);
		int slotLong = PlayerData.Instance.GetSlotLong("instance_depth", filename);
		short slotShort3 = PlayerData.Instance.GetSlotShort("flag_destroyed", filename);
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		short slotShort4 = PlayerData.Instance.GetSlotShort("n_bandit_camp_data_entries", filename);
		for (int i = 0; i < slotShort4; i++)
		{
			string slotString2 = PlayerData.Instance.GetSlotString("bandit_camp_data_entry_" + i + "_key", filename);
			string slotString3 = PlayerData.Instance.GetSlotString("bandit_camp_data_entry_" + i + "_val", filename);
			dictionary.Add(slotString2, slotString3);
		}
		return new BanditCampInstance(instance_name, slotShort, slotString, slotShort2, (float)slotLong / 10f, slotShort3 == 1, is_debug_data: false)
		{
			bandit_camp_data = dictionary
		};
	}

	public void SaveToDisk()
	{
		if (is_debug_data)
		{
			return;
		}
		string filename = "bandit-camp-instance(" + instance_name + ")";
		PlayerData.Instance.SetSlotShort("biome_id", biome_id, filename);
		PlayerData.Instance.SetSlotString("template", template, filename);
		PlayerData.Instance.SetSlotShort("instance_rot", instance_rot, filename);
		PlayerData.Instance.SetSlotLong("instance_depth", (int)(instance_depth * 10f), filename);
		PlayerData.Instance.SetSlotShort("flag_destroyed", (byte)(flag_destroyed ? 1 : 0), filename);
		PlayerData.Instance.SetSlotShort("n_bandit_camp_data_entries", bandit_camp_data.Count, filename);
		int num = 0;
		foreach (KeyValuePair<string, string> bandit_camp_datum in bandit_camp_data)
		{
			PlayerData.Instance.SetSlotString("bandit_camp_data_entry_" + num + "_key", bandit_camp_datum.Key, filename);
			PlayerData.Instance.SetSlotString("bandit_camp_data_entry_" + num + "_val", bandit_camp_datum.Value, filename);
			num++;
		}
	}

	private void GenerateRandomizedGems()
	{
		ChunkControl.cave_define correspondingCave = ChunkControl.Instance.GetCorrespondingCave(inventory_ctr.BiomeIdToCaveEntrance(biome_id));
		ChunkControl.cave_mineral_pairs cave_mineral_pairs = correspondingCave.possible_gem_pairs[Random.Range(0, correspondingCave.possible_gem_pairs.Length)];
		string value = cave_mineral_pairs.small_mineral;
		string value2 = cave_mineral_pairs.large_mineral;
		if (Random.value < 0.05f && correspondingCave.possible_SUPER_RARE_minerals.Length != 0)
		{
			ChunkControl.cave_mineral_pairs cave_mineral_pairs2 = correspondingCave.possible_SUPER_RARE_minerals[Random.Range(0, correspondingCave.possible_SUPER_RARE_minerals.Length)];
			value = cave_mineral_pairs2.small_mineral;
			value2 = cave_mineral_pairs2.large_mineral;
		}
		bandit_camp_data.TryAdd("RANDOM_BIOME_GEM", value);
		bandit_camp_data.TryAdd("RANDOM_BIOME_GEM_LARGE", value2);
		SaveToDisk();
	}

	private void GenerateRandomizedBoss()
	{
		string value = "";
		if (template == "BanditMines" || template == "BanditPrison")
		{
			value = BanditCampsControl.Instance.GetRandomBossNameFromFaction(biome_id, "BANDIT_FACTION");
		}
		else if (template == "StormWizards")
		{
			value = BanditCampsControl.Instance.GetRandomBossNameFromFaction(biome_id, "STORM_FACTION");
		}
		else if (template == "Farm")
		{
			value = BanditCampsControl.Instance.GetRandomBossNameFromFaction(biome_id, "FARMER_FACTION");
		}
		string biome_mob_a = "";
		string biome_mob_b = "";
		ChunkControl.Instance.AssignRandomBiomeMobs(biome_id, ref biome_mob_a, ref biome_mob_b);
		string[] array = new string[11] { "Metal DoubleDagger", "Metal Cleaver", "Titanium CurveSword", "Gold DoubleSword", "Uranium Hasta", "Magma SwirlSword", "Dark Scythe", "Ancient Lance", "Titanium Boomerang", "Gold Bow", "Uranium Crossbow" };
		string text = array[Random.Range(0, array.Length)];
		string[] array2 = new string[3] { "Metal Armor", "Uranium Armor", "Dark Armor" };
		string value2 = array2[Random.Range(0, array2.Length)];
		string[] array3 = new string[8] { "Metal Legion Helm", "Titanium Valkyrie Helm", "Gold Shogun Helm", "Uranium Brute Helm", "Magma Menace Helm", "Ice Solaris Helm", "Dark Skull Helm", "Ancient Eldritch Helm" };
		string value3 = array3[Random.Range(0, array3.Length)];
		string value4;
		if (text == "Titanium Boomerang" || text == "Gold Bow" || text == "Uranium Crossbow")
		{
			value4 = "0";
		}
		else
		{
			value4 = ((Random.value < 0.5f) ? "1" : "0");
		}
		bandit_camp_data.TryAdd("BOSS_NAME", value);
		bandit_camp_data.TryAdd("BOSS_ANIMAL_A", biome_mob_a);
		bandit_camp_data.TryAdd("BOSS_ANIMAL_B", biome_mob_b);
		bandit_camp_data.TryAdd("BOSS_WEAPON_MODEL", text);
		bandit_camp_data.TryAdd("BOSS_ARMOR_MODEL", value2);
		bandit_camp_data.TryAdd("BOSS_HELMET_MODEL", value3);
		bandit_camp_data.TryAdd("BOSS_WEAPON_DUAL_WIELD", value4);
		SaveToDisk();
	}

	public string GetData(string key)
	{
		if (!bandit_camp_data.ContainsKey(key))
		{
			EnsureGenerated(key);
		}
		return bandit_camp_data[key];
	}

	private void EnsureGenerated(string key)
	{
		switch (key)
		{
		case "RANDOM_BIOME_GEM":
		case "RANDOM_BIOME_GEM_LARGE":
			GenerateRandomizedGems();
			break;
		case "BOSS_NAME":
		case "BOSS_ANIMAL_A":
		case "BOSS_ANIMAL_B":
		case "BOSS_WEAPON_MODEL":
		case "BOSS_ARMOR_MODEL":
		case "BOSS_HELMET_MODEL":
		case "BOSS_WEAPON_DUAL_WIELD":
			GenerateRandomizedBoss();
			break;
		case "RAND_PAINT_1":
		case "RAND_PAINT_2":
			GenerateRandomizedPaints();
			break;
		case "FARM_TITLE":
		case "FARM_MOTTO":
		case "FARMER_NAME":
		case "CROP_1x1":
			GenerateFarm();
			break;
		}
	}

	private void GenerateRandomizedPaints()
	{
		string item_name = LootControl.Instance.paintbrushes_loot[Random.Range(0, LootControl.Instance.paintbrushes_loot.Count)].item_name;
		string item_name2 = LootControl.Instance.paintbrushes_loot[Random.Range(0, LootControl.Instance.paintbrushes_loot.Count)].item_name;
		bandit_camp_data.TryAdd("RAND_PAINT_1", item_name);
		bandit_camp_data.TryAdd("RAND_PAINT_2", item_name2);
		SaveToDisk();
	}

	private void GenerateFarm()
	{
		List<string> list = new List<string>();
		switch (biome_id)
		{
		case 0:
			list.AddRange(new string[] { "Berry Bush", "Spawner - Sticks", "Spawner - Nuts", "Beehive", "Cotton Plant", "Spawner - Dung" });
			break;
		case 1:
			list.AddRange(new string[] { "MoonBerry Bush", "Spawner - Snowballs" });
			break;
		case 2:
			list.AddRange(new string[] { "Cactus", "Spawner - Sticks", "Cotton Plant", "Hot Pepper Plant", "Spawner - Dung" });
			break;
		case 3:
			list.AddRange(new string[] { "Spawner - Sticks", "Salmonberry Bush", "Goldberry Bush", "Dug-up Red Mushroom", "Dug-up Brown Mushroom", "Giant Red Mushroom", "Spawner - Dung" });
			break;
		case 4:
		case 5:
			list.Add("Spawner - Coconuts");
			break;
		case 6:
		case 7:
			list.AddRange(new string[] { "Dug-up Brown Mushroom", "Spawner - Sticks", "Dug-up Purple Mushroom", "Spiderhive", "Giant Purple Mushroom", "Spawner - Dung" });
			break;
		case 8:
			list.AddRange(new string[] { "Spawner - Sticks", "Spawner - Nuts", "Dug-up Brown Mushroom", "Dug-up Wheat", "Dug-up Pumpkin", "Giant Brown Mushroom" });
			break;
		case 9:
			list.AddRange(new string[] { "Spawner - Sticks", "Lavender Bush", "Tea Tree", "Flowers" });
			break;
		}
		string text = list[Random.Range(0, list.Count)];
		List<string> mottos = new List<string>();
		List<string> dialogues = new List<string>();
		string title;
		switch (text)
		{
		case "Spawner - Coconuts":
			title = "SURNAME Coconut Farm";
			mottos.Add("Shake well, then break shell!");
			mottos.Add("MILK THE PALM, MORTAL!");
			dialogues.Add("The nuts fall without warning");
			dialogues.Add("I SELL MILK OF THE COCO");
			break;
		case "Lavender Bush":
			title = "SURNAME Lavender Farm";
			mottos.Add("Stop sniffing - you found us");
			mottos.Add("RELAX... OR ELSE!");
			dialogues.Add("Use sparingly � it�s pretty fragrant");
			dialogues.Add("THEY'RE PURPLE WEEDS - BUT PEOPLE BUY THEM");
			break;
		case "Spiderhive":
			title = "SURNAME Silk Farm";
			mottos.Add("When life gives you spiders.. uh");
			mottos.Add("SPIDER PARTY 24/7!");
			dialogues.Add("Sometimes I catch spiders; sometimes they catch me");
			dialogues.Add("I HARVEST WEBBING AND PRETEND IT�S NORMAL");
			break;
		case "Spawner - Sticks":
			title = "SURNAME Stick Farm";
			mottos.Add("Wood you believe these deals?");
			mottos.Add("ALL HAIL THE STICK KING!");
			dialogues.Add("My sticks were once used in the Great Twig War");
			dialogues.Add("I AM ONE WITH THE STICK. YOU WILL BE STICK!");
			break;
		case "Hot Pepper Plant":
			title = "SURNAME Hot Pepper Farm";
			mottos.Add("No pain, no flavor!");
			mottos.Add("CRY SPICE TEARS!");
			dialogues.Add("Eat at your peril.");
			dialogues.Add("My tears are just hot sauce in liquid form!");
			break;
		case "Flowers":
			title = "SURNAME Flower Farm";
			mottos.Add("Thorns included for your protection");
			mottos.Add("BLOOM AND DOOM!");
			dialogues.Add("These brighten up any room!");
			dialogues.Add("THEY BLOOM; I JUST STAND HERE IN SILENCE.");
			break;
		case "Beehive":
			title = "SURNAME Honeycomb Farm";
			mottos.Add("Honey so good it stings!");
			mottos.Add("OBEY THE QUEEN, DRINK THE GOOP!");
			dialogues.Add("Our bees are unionized");
			dialogues.Add("Bees told me to say HI.");
			break;
		case "Cactus":
			title = "SURNAME Cactus Farm";
			mottos.Add("Prickly on purpose");
			mottos.Add("HUG THE SPIKES!");
			dialogues.Add("APPROACH AT YOUR OWN RISK");
			dialogues.Add("I AM CACTUS GOD - fear my needles!");
			break;
		case "Dug-up Pumpkin":
			title = "SURNAME Pumpkin Farm";
			mottos.Add("Gourds of glory");
			mottos.Add("EMBRACE THE GOURD!");
			dialogues.Add("Great for pies, soups, or carving!");
			dialogues.Add("I JUDGE PUMPKINS BY THEIR ORANGE INTENSITY");
			break;
		case "Spawner - Snowballs":
			title = "SURNAME Snowball Farm";
			mottos.Add("Coolness you can throw.");
			mottos.Add("UNLEASH THE ICEBOUND WRATH!");
			dialogues.Add("Grab some before they melt");
			dialogues.Add("I ROLL ICE INTO BALLS BECAUSE REASONS");
			break;
		case "Giant Brown Mushroom":
		case "Giant Red Mushroom":
		case "Dug-up Brown Mushroom":
		case "Dug-up Purple Mushroom":
		case "Dug-up Red Mushroom":
		case "Giant Purple Mushroom":
			title = "SURNAME Mushroom Farm";
			mottos.Add("More shrooms, less gloom.");
			mottos.Add("SPREAD THE MYCELIAL PLAGUE!");
			dialogues.Add("They're easy to cook up and don�t need much fuss");
			dialogues.Add("I married a mushroom once.");
			break;
		case "Cotton Plant":
			title = "SURNAME Cotton Farm";
			mottos.Add("Fluff you very much!");
			mottos.Add("WRAP YOUR LIFE IN FLUFF OR PERISH!");
			dialogues.Add("I spend my afternoons chasing fluff.");
			dialogues.Add("HARVESTING FLUFF IS MY FAVORITE HOBBY");
			break;
		case "Tea Tree":
			title = "SURNAME Tea Tree Farm";
			mottos.Add("Tea time, all the time");
			mottos.Add("SIP IT, COWARD!");
			dialogues.Add("Steep these for two minutes and you�re all set.");
			dialogues.Add("I POUR WATER OVER LEAVES FOR A LIVING");
			break;
		case "Berry Bush":
		case "Goldberry Bush":
		case "MoonBerry Bush":
		case "Salmonberry Bush":
			title = "SURNAME Berry Farm";
			mottos.Add("Berrylicious and kinda suspicious!");
			mottos.Add("EAT BERRIES, FEEL NOTHING!");
			dialogues.Add("Eat one and you'll suddenly understand the meaning of life...");
			dialogues.Add("BERRIES! BERRIES FOR YOUR SOULSSSS!");
			break;
		case "Spawner - Dung":
			title = "SURNAME Dung Farm";
			mottos.Add("Quality you can smell");
			mottos.Add("So fresh, it's still steaming!");
			dialogues.Add("Made fresh daily. No one else involved.");
			dialogues.Add("YOU SMELL THAT? THAT'S VALUE");
			break;
		case "Dug-up Wheat":
			title = "SURNAME Wheat Farm";
			mottos.Add("Get your carbs the classy way.");
			mottos.Add("CARBS OR DEATH!");
			dialogues.Add("I bake bread in my head and dream in dough");
			dialogues.Add("I GROW WHEAT");
			break;
		case "Spawner - Nuts":
			title = "SURNAME Nut Farm";
			mottos.Add("Nut your average farm!");
			mottos.Add("OUR NUTS SHALL SEED YOUR NIGHTMARES!");
			dialogues.Add("I once went nuts for these nuts. Now I live here.");
			dialogues.Add("These nuts will haunt your dreams");
			break;
		default:
			title = "SURNAME Farm";
			mottos.Add("");
			dialogues.Add("");
			break;
		}
		string randTextFileEntry = GetRandTextFileEntry("SharedFactionData/FARMER_FACTION/random_surnames");
		string value = GetRandTextFileEntry("SharedFactionData/FARMER_FACTION/random_first_names") + " " + randTextFileEntry;
		bandit_camp_data.TryAdd("FARM_TITLE", title.Replace("SURNAME", randTextFileEntry));
		bandit_camp_data.TryAdd("FARM_MOTTO", mottos[Random.Range(0, mottos.Count)]);
		bandit_camp_data.TryAdd("CROP_1x1", text);
		bandit_camp_data.TryAdd("FARMER_NAME", value);
		bandit_camp_data.TryAdd("FARMER_DIALOGUE2", dialogues[Random.Range(0, dialogues.Count)]);
		SaveToDisk();
	}

	private string GetRandTextFileEntry(string path)
	{
		bool file_exists = false;
		List<string> textFileLines = ResourceControl.Instance.GetTextFileLines(path, ref file_exists);
		if (!file_exists)
		{
			return "???";
		}
		return textFileLines[Random.Range(0, textFileLines.Count)];
	}
}
