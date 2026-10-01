using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class CollectEffect : MonoBehaviour
{
	[SerializeField] GameObject itemOrigin;
	[SerializeField] int numberOfInstance = 1;
	[SerializeField] float explodeTime = 0.5f;
	[SerializeField] float moveSpeed = 20;
	[SerializeField] Vector3 targetOffset = Vector3.zero;
	[SerializeField] bool showOrigin = false;
	[SerializeField] bool showTarget = false;
	[SerializeField] UpdateMethod updateMethod = UpdateMethod.Update;
	public UnityEngine.Events.UnityEvent<GameObject> OnItemCollected;
	public UnityEngine.Events.UnityEvent OnCollectionComplete;

	Transform target;
	GameObject[] items;

	private void Start()
	{
		itemOrigin.gameObject.SetActive(showOrigin);
	}

	public void Collect(Transform target)
	{
		enabled = true;
		StartCoroutine(IECollect(target));
	}

	IEnumerator IECollect(Transform target)
	{
		itemOrigin.gameObject.SetActive(false);
		items = new GameObject[numberOfInstance];

		for (var i = 0; i < numberOfInstance; i++)
		{
			items[i] = Instantiate(itemOrigin, transform.root);
			currentItem = items[i];
			currentItem.gameObject.SetActive(true);
			currentItem.transform.position = transform.position + Random.onUnitSphere;
			currentItem.transform.DOMove(transform.position + Random.onUnitSphere * 3f, explodeTime);
		}
		yield return new WaitForSeconds(0.5f);
		this.target = target;
	}

	Vector3 itemPos, targetPos;
	GameObject currentItem;
	int flyingItemCount;
	private void Update()
	{
		if (updateMethod == UpdateMethod.Update) CollectAnimation();
	}

	private void FixedUpdate()
	{
		if (updateMethod == UpdateMethod.FixedUpdate) CollectAnimation();
	}

	void CollectAnimation()
	{
		if (target == null) return;
		targetPos = target.position + targetOffset;
		flyingItemCount = 0;
		for (var i = 0; i < numberOfInstance; i++)
		{
			currentItem = items[i];
			if (!currentItem.gameObject.activeInHierarchy)
			{
				flyingItemCount++;
				continue;
			}
			itemPos = currentItem.transform.position;
			currentItem.transform.position = Vector3.MoveTowards(itemPos, targetPos, moveSpeed * Time.deltaTime);
			if (Vector3.SqrMagnitude(targetPos - itemPos) < 2f)
			{
				currentItem.gameObject.SetActive(false);
				OnItemCollected?.Invoke(currentItem);
			}
		}

		if (flyingItemCount == items.Length && OnCollectionComplete != null)
		{
			OnCollectionComplete?.Invoke();
			enabled = false;
		}
	}

	public enum UpdateMethod
	{
		Update,
		FixedUpdate
	}
}
