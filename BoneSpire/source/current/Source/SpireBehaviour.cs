using System;
using UnityEngine;

namespace GreyPoint.BoneSpire;

public sealed class SpireBehaviour : MonoBehaviour
{
	public bool IsGreater;
    public bool IsTrophy;
    public TrophyHalo Halo;
    private SpireMounts mounts;

	public Transform VisualRoot;

	public BoxCollider GrowingBody;

	public Transform UpperPost;

	public Transform TopPost;

	private Collider[] _bodyColliders;

	internal Collider[] BodyColliders
	{
		get
		{
			if (_bodyColliders == null)
			{
				var body = transform.Find("BS_Collision");
				_bodyColliders = body != null ? body.GetComponentsInChildren<Collider>(true) : Array.Empty<Collider>();
			}
			return _bodyColliders;
		}
	}

	private int _variant;

	private int _detail = -1;

	private float _nextDetail;

	private Container _container;

	private ZNetView _view;

	private Inventory _inventory;

	private int _stage = -1;

	private bool _hadBones;

	private float _nextRefresh;

	private bool _visualError;

	internal const string CountKey = "gp_bs_bones_v1";

	public int Capacity => SpireRules.Capacity(IsGreater, StorageRules.BoneStackSize());

	public int Stored { get; private set; }

	private void Start()
	{
		mounts = GetComponent<SpireMounts>();
		_view = GetComponent<ZNetView>();
		_container = GetComponent<Container>();
		if (!(_view == null) && _view.IsValid() && !(_container == null))
		{
			if (IsGreater) SpireAtmosphere.Register(this);
            if (Halo != null) Halo.Placed();
			Vector3 position = base.transform.position;
			int num = (Mathf.RoundToInt(position.x * 10f) * 73856093) ^ (Mathf.RoundToInt(position.z * 10f) * 19349663);
			_variant = (int)((!IsGreater) ? ((uint)num % 3u) : 0);
			if (!IsGreater)
			{
				VisualRoot.localRotation = Quaternion.Euler(0f, (uint)num % 360u, 0f);
			}
			_inventory = _container.GetInventory();
			if (_inventory != null)
			{
				StorageRules.Track(_inventory, this);
				Inventory inventory = _inventory;
				inventory.m_onChanged = (Action)Delegate.Combine(inventory.m_onChanged, new Action(InventoryChanged));
				SpawnProtection.Invalidate();
				Refresh();
			}
		}
	}

	private void OnDestroy()
	{
        if (IsGreater) SpireAtmosphere.Unregister(this);
		if (_inventory != null)
		{
			Inventory inventory = _inventory;
			inventory.m_onChanged = (Action)Delegate.Remove(inventory.m_onChanged, new Action(InventoryChanged));
			StorageRules.Untrack(_inventory);
		}
		SpawnProtection.Invalidate();
	}

	private void InventoryChanged()
	{
		if (StorageRules.IsLoading(_inventory)) return;
		StorageRules.Repack(_inventory, notify: true);
		if (_view != null && _view.IsValid() && _view.IsOwner())
		{
			int num = StorageRules.Count(_inventory);
			ZDO zDO = _view.GetZDO();
			if (zDO.GetInt("gp_bs_bones_v1", -1) != num)
			{
				zDO.Set("gp_bs_bones_v1", num);
			}
		}
		_nextRefresh = 0f;
		SpawnProtection.Invalidate();
		Refresh();
	}

	private void Update()
	{
		if (Time.time >= _nextDetail)
		{
			_nextDetail = Time.time + 0.35f;
			Camera main = Camera.main;
			float num = ((main != null) ? Vector3.Distance(main.transform.position, base.transform.position + Vector3.up * (IsGreater ? 10f : 6f)) : 0f);
			int num2 = ((num > 200f) ? 3 : ((num > 70f) ? 2 : ((num > 25f) ? 1 : 0)));
			if (num2 != _detail)
			{
				bool ready = BoneMesh.Ready(IsGreater,num2,_variant);
                if (ready || _detail == 3)
                {
                    _detail = ready ? num2 : 0;
                    if (Halo != null) Halo.SetDetail(_detail);
                    BoneMesh.SetModel(VisualRoot,IsGreater,Math.Max(0,_stage),_detail,_variant);
                }
			}
		}
		if (_inventory != null && !(Time.time < _nextRefresh))
		{
			_nextRefresh = Time.time + 0.5f;
			Refresh();
		}
	}

	private void Refresh()
	{
		if (_view == null || !_view.IsValid())
		{
			return;
		}
		int num = StorageRules.Count(_inventory);
		if (_view.IsOwner())
		{
			if (_view.GetZDO().GetInt("gp_bs_bones_v1", -1) != num)
			{
				_view.GetZDO().Set("gp_bs_bones_v1", num);
			}
		}
		else
		{
			num = _view.GetZDO().GetInt("gp_bs_bones_v1", num);
		}
		if (Stored != num)
		{
			SpawnProtection.Invalidate();
		}
		Stored = num;
		int num2 = SpireRules.Stage(num, IsGreater, Capacity);
		bool flag = num > 0;
		if (_visualError || (num2 == _stage && (IsGreater || flag == _hadBones)))
		{
			return;
		}
		try
		{
			BoneMesh.SetModel(VisualRoot, IsGreater, num2, Math.Max(0, _detail), _variant);
			if (!IsGreater)
			{
				float num3 = Math.Max(IsTrophy ? 8f : 4f, SpireRules.LesserHeight(num2));
                if (Halo != null) Halo.Grow(BoneMesh.CoveringTop(_variant, num2));
				NativeTimber.Show(UpperPost, num3 > 4f);
				NativeTimber.Show(TopPost, num3 > 8f);
				if (GrowingBody != null)
				{
					GrowingBody.center = new Vector3(0f, num3 * 0.5f, 0f);
					GrowingBody.size = new Vector3(GrowingBody.size.x, num3, GrowingBody.size.z);
				}
			}
			_stage = num2;
			_hadBones = flag;
		}
		catch (Exception ex)
		{
			_visualError = true;
			BoneSpirePlugin.Log.LogError("Spire visual update failed; retaining last model. " + ex);
		}
	}

	public string Status()
	{
        string text;
        if (IsGreater)
        {
            float radius = SpireRules.Radius(Stored, Capacity, SpawnProtection.BonusAt(transform.position));
            text = "\nProtection radius: " + radius.ToString("0.###") + " m";
        }
        else
        {
            bool linked = SpawnProtection.HasGreaterAt(transform.position);
            float amount = linked ? SpireRules.LesserBonus(Stored, Capacity) : 0f;
            text = (linked ? "\nGreater Spire in range" : "\nNo Greater Spire in range") +
                "\nContribution: " + amount.ToString("0.###") + " m";
        }
        if (mounts != null) text += mounts.Hover();
		if (StorageRules.IsRecovering(_inventory))
		{
			text += "\nLegacy contents preserved. Withdraw items to finish resizing.";
		}
		return text;
	}
}
