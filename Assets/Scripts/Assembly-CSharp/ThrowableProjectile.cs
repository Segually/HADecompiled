using UnityEngine;

public class ThrowableProjectile : MonoBehaviour
{
	public GameObject hide_on_collide;

	public ParticleSystem stop_on_collide;

	private InventoryItem thrown_item;

	private int damage;

	private float speed;

	private GameObject target;

	private Vector3 target_pos;

	private GameObject attacker;

	private string collide_prefab_path;

	private GameObject destroy_root;

	private bool exploded;

	public void ShootAt(InventoryItem thrown_item, int damage, float speed, Vector3 target_pos, GameObject target_obj, GameObject attacker, string collide_prefab_path)
	{
	}

	public void SetDestroyRoot(GameObject destroy_root)
	{
	}

	private void FixedUpdate()
	{
	}

	private void Explode()
	{
	}
}
