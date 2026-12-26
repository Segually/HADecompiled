using UnityEngine;

public class ThrowableProjectile : MonoBehaviour
{
	public GameObject hide_on_collide;

	public ParticleSystem stop_on_collide;

	private InventoryItem thrown_item = new InventoryItem("");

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
		this.thrown_item = thrown_item;
		this.damage = damage;
		this.speed = speed;
		this.target_pos = target_pos;
		target = target_obj;
		this.attacker = attacker;
		this.collide_prefab_path = collide_prefab_path;
	}

	public void SetDestroyRoot(GameObject destroy_root)
	{
		this.destroy_root = destroy_root;
	}

	private void FixedUpdate()
	{
		if (!exploded)
		{
			if (target != null)
			{
				target_pos = target.transform.position;
			}
			base.transform.LookAt(target_pos);
			base.transform.position += base.transform.forward * speed;
			if ((base.transform.position - target_pos).magnitude < 0.5f)
			{
				Explode();
			}
		}
	}

	private void Explode()
	{
		exploded = true;
		if (hide_on_collide != null)
		{
			hide_on_collide.SetActive(false);
		}
		if (stop_on_collide != null)
		{
			stop_on_collide.Stop();
		}
		if (target != null)
		{
			inventory_ctr.Instance.ApplyThrowableHit(thrown_item, target, base.transform.position);
		}
		if (collide_prefab_path != "")
		{
			Vector3 collide_pos = ((target != null) ? target.transform.position : target_pos);
			ResourceControl.Instance.AsyncInstantiateRangedObj(collide_prefab_path, delegate(GameObject collide_instance)
			{
				collide_instance.transform.position = collide_pos;
				Object.Destroy(collide_instance, 2f);
			});
		}
		Object.Destroy((destroy_root != null) ? destroy_root : base.gameObject, 1.5f);
	}
}
