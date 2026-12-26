using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.SceneManagement;
using Unity.Services.Core;

public class InAppPurchaseControl : MonoBehaviour, IStoreListener
{
	public enum intialize_state_t
	{
		unknown = 0,
		succeed = 1,
		failed = 2
	}

	public static InAppPurchaseControl Instance;

	private static IStoreController m_StoreController;

	private static IExtensionProvider m_StoreExtensionProvider;

	public intialize_state_t initialize_state;

	private IAppleExtensions m_AppleExtensions;

	public Dictionary<string, string> price_infos = new Dictionary<string, string>();

	public IEnumerator InitializeUnityGamingServicesThenIAP()
	{
		if (UnityServices.State != ServicesInitializationState.Initialized)
		{
			var task = UnityServices.InitializeAsync();
			while (!task.IsCompleted) yield return null;
			if (task.IsFaulted || task.IsCanceled) Debug.LogError("Failed to initialize Unity Gaming Services.\n" + task.Exception?.Message);
			else Debug.Log("Unity Gaming Services successfully initialized.");
		}
		else Debug.Log("Unity Gaming Services is already initialized.");
		if (m_StoreController == null) InitializePurchasing();
	}

	public void InitializePurchasing()
	{
		if (IsInitialized()) return;
		ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
		foreach (string name in purchase_structs_ordering)
		{
			string key = InAppPurchaseUtils.Instance.GetPurchaseableKey(name);
			string type = InAppPurchaseUtils.Instance.GetPurchaseableType(name);
			if (type == "subscription")
			{
				StoreSpecificIds ids = new StoreSpecificIds();
				ids.Add("no_ads_subscription", AppleAppStore.Name);
				ids.Add("no_ads_subscr", GooglePlay.Name);
				builder.AddProduct("no_ads_subscr", ProductType.Subscription, ids);
			}
			else if (type == "consumable" && key != "doCOMPANION" && key != "doMUTATE") builder.AddProduct(key, ProductType.Consumable);
			else if (type == "permanent") builder.AddProduct(key, ProductType.NonConsumable);
		}
		UnityPurchasing.Initialize(this, builder);
	}

	private bool IsInitialized()
	{
		return m_StoreController != null && m_StoreExtensionProvider != null;
	}

	public void BuyProductID(string productId)
	{
		if (IsInitialized())
		{
			Product product = m_StoreController.products.WithID(productId);
			if (product != null && product.availableToPurchase)
			{
				m_StoreController.InitiatePurchase(product);
				return;
			}
		}
		if (GetCurrSceneName() == "Game")
		{
			ShopControl.Instance.OnTransactionFailed();
		}
	}

	public void RestoreSubscription()
	{
		if (!IsInitialized())
		{
			PopupControl.Instance.ShowMessage("ERROR - Extension provider not initialized", PopupControl.context.message);
			return;
		}
		PopupControl.Instance.ShowConnecting("Restoring Purchases", PopupControl.context.loading_NO_TIMEOUT);
		StartCoroutine(DelayedRestorePurchases());
	}

	private IEnumerator DelayedRestorePurchases()
	{
		yield return new WaitForSeconds(0.5f);
		TryRestorePurchases();
	}

	public void TryRestorePurchases()
	{
		m_StoreExtensionProvider.GetExtension<IAppleExtensions>().RestoreTransactions(delegate(bool success, string message)
		{
			if (success)
			{
				PopupControl.Instance.ShowMessage("Restoration complete!\n<color=#aaaaaa>(You might have to reboot the game)</color>", PopupControl.context.message);
				if (GetCurrSceneName() == "Game" && ShopControl.Instance != null) ShopControl.Instance.RedrawAll();
			}
			else PopupControl.Instance.ShowMessage("ERROR - Restoration could not complete", PopupControl.context.message);
		});
	}

	private void OnDeferred(Product item)
	{
		Debug.Log("Purchase deferred: " + item.definition.id);
	}

	public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
	{
		initialize_state = intialize_state_t.succeed;
		m_StoreController = controller;
		m_StoreExtensionProvider = extensions;
		m_AppleExtensions = extensions.GetExtension<IAppleExtensions>();
		m_AppleExtensions.RegisterPurchaseDeferredListener(OnDeferred);
		Dictionary<string, string> introductory = m_AppleExtensions.GetIntroductoryPriceDictionary();
		curr_subscription_status = subscription_status.NOT_SUBSCRIBED;
		foreach (Product product in controller.products.all)
		{
			if (product.receipt != null)
			{
				string intro = introductory != null && introductory.ContainsKey(product.definition.storeSpecificId) ? introductory[product.definition.storeSpecificId] : null;
				if (product.definition.type == ProductType.Subscription)
				{
					SubscriptionInfo info = new SubscriptionManager(product, intro).getSubscriptionInfo();
					if (info.isSubscribed() == Result.True && info.isExpired() == Result.False) curr_subscription_status = subscription_status.SUBSCRIBED;
				}
			}
			if (price_infos.ContainsKey(product.definition.id)) price_infos[product.definition.id] = product.metadata.localizedPriceString;
			else price_infos.Add(product.definition.id, product.metadata.localizedPriceString);
		}
		if (PlayerData.Instance.GetGlobalShort("no_ads") == 1)
		{
			curr_subscription_status = subscription_status.SUBSCRIBED;
		}
		if (GetCurrSceneName() == "Game")
		{
			ShopControl.Instance.ShopFinishedLoading();
		}
		fully_initialized = true;
	}

	public void OnInitializeFailed(InitializationFailureReason error)
	{
		initialize_state = intialize_state_t.failed;
		if (GetCurrSceneName() == "Game")
		{
			ShopControl.Instance.ShopFailedLoading();
		}
	}

	public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
	{
		string id = args.purchasedProduct.definition.id;
		if (id.Equals("30gems", StringComparison.Ordinal))
		{
			PlayerData.Instance.SetGlobalShort("GEMS", (short)(PlayerData.Instance.GetGlobalShort("GEMS") + 30));
		}
		else if (id.Equals("60gems", StringComparison.Ordinal))
		{
			PlayerData.Instance.SetGlobalShort("GEMS", (short)(PlayerData.Instance.GetGlobalShort("GEMS") + 60));
		}
		else if (id.Equals("no_ads_subscr", StringComparison.Ordinal))
		{
			curr_subscription_status = subscription_status.SUBSCRIBED;
		}
		else if (id != "doCOMPANION" && id != "doMUTATE")
		{
			InAppPurchaseUtils.Instance.UnlockIfPermanent(id);
		}
		if (GetCurrSceneName() == "Game")
		{
			ShopControl.Instance.OnTransactionSucceed(id);
		}
		return PurchaseProcessingResult.Complete;
	}

	public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
	{
		if (GetCurrSceneName() == "Game")
		{
			ShopControl.Instance.OnTransactionFailed();
		}
	}

	private string GetCurrSceneName()
	{
		return SceneManager.GetActiveScene().name;
	}

	public void OnInitializeFailed(InitializationFailureReason error, string message)
	{
	}


	public enum subscription_status
	{
		undetermined = 0,
		SUBSCRIBED = 1,
		NOT_SUBSCRIBED = 2
	}


	public string[] purchase_structs_ordering;


	public bool fully_initialized;


	public subscription_status curr_subscription_status;


	public void Init()
	{
		StartCoroutine(InitializeUnityGamingServicesThenIAP());
	}


	public void EnableRemoveAds()
	{
		curr_subscription_status = subscription_status.SUBSCRIBED;
	}
}
