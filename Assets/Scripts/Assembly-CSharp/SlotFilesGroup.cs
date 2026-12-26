using System;
using System.Collections.Generic;
using System.IO;

public class SlotFilesGroup
{
	private string folder = "";

	public Dictionary<string, SingleFile> loaded_files = new Dictionary<string, SingleFile>();

	public SlotFilesGroup(string folder)
	{
		this.folder = folder;
	}

	public void InstantlySaveAll()
	{
		foreach (KeyValuePair<string, SingleFile> loaded_file in loaded_files)
		{
			if (loaded_file.Value.edited_since_load)
			{
				SaveSlotFile(loaded_file.Key);
			}
		}
	}

	public string[] FindRelatedFiles()
	{
		return Directory.GetFiles(GetFolderPath());
	}

	public void SaveSlotFile(string generic_filename)
	{
		SingleFile file = GetFile(generic_filename);
		if (file != null)
		{
			byte[] bytes = file.ToByteArray();
			EnsureFolder();
			File.WriteAllBytes(CombinePath(GetFolderPath(), generic_filename), bytes);
			file.edited_since_load = false;
		}
	}

	public SingleFile GetFile(string generic_filename)
	{
		if (string.IsNullOrEmpty(generic_filename))
		{
			return null;
		}
		if (loaded_files.TryGetValue(generic_filename, out var value))
		{
			CancelPendingDeload(generic_filename);
			return value;
		}
		EnsureFolder();
		string full_path = CombinePath(GetFolderPath(), generic_filename);
		SingleFile singleFile = PlayerData.Instance.TryLoadFromDiskWithNoExtension(full_path);
		if (singleFile == null)
		{
			singleFile = new SingleFile();
		}
		if (!loaded_files.ContainsKey(generic_filename))
		{
			loaded_files.Add(generic_filename, singleFile);
		}
		return singleFile;
	}

	public void DeloadUnusedFiles()
	{
		if (PlayerData.useCodexOptimizations)
		{
			foreach (KeyValuePair<string, SingleFile> loaded_file in loaded_files)
			{
				if ((DateTime.Now - loaded_file.Value.last_time_used).TotalSeconds > 30.0)
				{
					QueuePendingDeload(loaded_file.Key);
				}
			}
			return;
		}
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, SingleFile> loaded_file in loaded_files)
		{
			if ((DateTime.Now - loaded_file.Value.last_time_used).TotalSeconds > 30.0)
			{
				if (loaded_file.Value.edited_since_load)
				{
					SaveSlotFile(loaded_file.Key);
				}
				list.Add(loaded_file.Key);
			}
		}
		foreach (string item in list)
		{
			loaded_files.Remove(item);
		}
	}

	public void DeleteOneFile(string generic_file_name)
	{
		CancelPendingDeload(generic_file_name);
		if (loaded_files.ContainsKey(generic_file_name))
		{
			loaded_files.Remove(generic_file_name);
		}
		string path = CombinePath(GetFolderPath(), generic_file_name);
		if (File.Exists(path))
		{
			File.Delete(path);
		}
	}


	private readonly Queue<string> pending_deload_queue = new Queue<string>();


	private readonly HashSet<string> pending_deload_set = new HashSet<string>();


	private static string CombinePath(string a, string b)
	{
		return Path.Combine(a, b);
	}


	private string GetFolderPath()
	{
		return CombinePath(Startup.persistentDataPath, folder);
	}


	private void EnsureFolder()
	{
		string folderPath = GetFolderPath();
		if (!Directory.Exists(folderPath))
		{
			Directory.CreateDirectory(folderPath);
		}
	}


	public bool ProcessOnePendingDeload()
	{
		while (pending_deload_queue.Count > 0)
		{
			string text = pending_deload_queue.Dequeue();
			if (!pending_deload_set.Remove(text) || !loaded_files.TryGetValue(text, out var value) || value == null || (DateTime.Now - value.last_time_used).TotalSeconds <= 30.0)
			{
				continue;
			}
			if (value.edited_since_load)
			{
				SaveSlotFile(text);
			}
			if (loaded_files.TryGetValue(text, out value) && (DateTime.Now - value.last_time_used).TotalSeconds > 30.0)
			{
				loaded_files.Remove(text);
			}
			return true;
		}
		return false;
	}


	private void QueuePendingDeload(string generic_file_name)
	{
		if (!string.IsNullOrEmpty(generic_file_name) && pending_deload_set.Add(generic_file_name))
		{
			pending_deload_queue.Enqueue(generic_file_name);
		}
	}


	private void CancelPendingDeload(string generic_file_name)
	{
		if (!string.IsNullOrEmpty(generic_file_name))
		{
			pending_deload_set.Remove(generic_file_name);
		}
	}
}
