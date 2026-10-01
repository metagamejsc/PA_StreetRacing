using UnityEngine;

public class Hovl_Laser : MonoBehaviour
{
	[SerializeField] GameObject HitEffect;
	[SerializeField] float HitOffset = 0;
	[SerializeField] bool useLaserRotation = false;
	[SerializeField] float MaxLength = 10;
	[SerializeField] float MainTextureLength = 1f;
	[SerializeField] float NoiseTextureLength = 1f;

	private Vector4 Length = new Vector4(1, 1, 1, 1);
	private LineRenderer laserLine;
	private ParticleSystem[] muzzlePsList;
	private ParticleSystem[] hitPsList;
	RaycastHit hit;
	public RaycastHit Hit => hit;

	void Start()
	{
		laserLine = GetComponent<LineRenderer>();
		laserLine.useWorldSpace = true;
		muzzlePsList = GetComponentsInChildren<ParticleSystem>();
		hitPsList = HitEffect.GetComponentsInChildren<ParticleSystem>();
	}

	void Update()
	{
		laserLine.material.SetTextureScale("_MainTex", new Vector2(Length[0], Length[1]));
		laserLine.material.SetTextureScale("_Noise", new Vector2(Length[2], Length[3]));

		laserLine.SetPosition(0, transform.position);
		if (Physics.Raycast(transform.position, transform.forward, out hit, MaxLength, Physics.AllLayers, QueryTriggerInteraction.Ignore))
		{
			laserLine.SetPosition(1, hit.point);

			HitEffect.transform.position = hit.point + hit.normal * HitOffset;
			if (useLaserRotation)
				HitEffect.transform.rotation = transform.rotation;
			else
				HitEffect.transform.LookAt(hit.point + hit.normal);

			foreach (var AllPs in muzzlePsList)
			{
				if (!AllPs.isPlaying) AllPs.Play();
			}

			Length[0] = MainTextureLength * (Vector3.Distance(transform.position, hit.point));
			Length[2] = NoiseTextureLength * (Vector3.Distance(transform.position, hit.point));
		}
		else
		{
			hit = new RaycastHit();
			var EndPos = transform.position + transform.forward * MaxLength;
			laserLine.SetPosition(1, EndPos);
			HitEffect.transform.position = EndPos;
			foreach (var AllPs in hitPsList)
			{
				if (AllPs.isPlaying) AllPs.Stop();
			}

			Length[0] = MainTextureLength * (Vector3.Distance(transform.position, EndPos));
			Length[2] = NoiseTextureLength * (Vector3.Distance(transform.position, EndPos));
		}

	}

	public void Disable()
	{
		enabled = false;
		if (laserLine != null)
		{
			laserLine.enabled = false;
		}

		if(muzzlePsList != null)
		foreach (var AllPs in muzzlePsList)
		{
			if (AllPs.isPlaying) AllPs.Stop();
		}
	}

	public void Enable()
	{
		enabled = true;
		if (laserLine != null)
		{
			laserLine.enabled = true;
		}

		if(muzzlePsList != null)
		foreach (var AllPs in muzzlePsList)
		{
			if (AllPs.isPlaying) AllPs.Stop();
		}
	}

	private void OnDrawGizmos()
	{
		if(hit.rigidbody != null)
		{
			Gizmos.DrawSphere(hit.point, 0.5f);
		}
	}
}
