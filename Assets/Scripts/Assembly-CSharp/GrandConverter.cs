using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GrandConverter : MonoBehaviour
{
	public static GrandConverter Instance;

	public GameObject notif_screen;

	public GameObject progress_bar_screen;

	public TextMeshProUGUI progress_text;

	public TextMeshProUGUI header_text;

	public TextMeshProUGUI filename_text;

	public Image fill_bar;

	private void Start()
	{
		Instance = this;
		notif_screen.SetActive(true);
		progress_bar_screen.SetActive(false);
	}

	private IEnumerator BeginConverting()
	{
		header_text.text = "Installing";
		DrawProgressBar(0.05f);
		yield return new WaitForSeconds(0.25f);
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Menu");
		while (!asyncLoad.isDone)
		{
			yield return null;
		}
	}

	public void PressOkay()
	{
		notif_screen.SetActive(false);
		progress_bar_screen.SetActive(true);
		StartCoroutine(BeginConverting());
	}

	public void DrawProgressBar(float p)
	{
		float x = ((RectTransform)fill_bar.transform.parent).sizeDelta.x;
		fill_bar.rectTransform.sizeDelta = new Vector2(x * p, fill_bar.rectTransform.sizeDelta.y);
		fill_bar.rectTransform.anchoredPosition = new Vector2(x * p * 0.5f, fill_bar.rectTransform.anchoredPosition.y);
		progress_text.text = "Progress " + (int)(p * 100f) + "%";
	}

	public void SetProgressText(string text)
	{
		progress_text.text = text;
	}
}
