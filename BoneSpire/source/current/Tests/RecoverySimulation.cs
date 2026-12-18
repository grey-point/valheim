// Test doubles for the destruction callback paths observed in the local Valheim IL.
public partial class Container {
 void Save(){var p=new ZPackage();m_inventory.Save(p);m_nview.GetZDO().Set(ZDOVars.s_items,p.GetArray());m_lastRevision=m_nview.GetZDO().DataRevision;}
 bool LoadNative(){var z=m_nview.GetZDO();if(z.DataRevision==m_lastRevision||m_inUse)return false;m_lastRevision=z.DataRevision;var data=z.GetByteArray(ZDOVars.s_items);if(data==null)return true;m_loading=true;m_inventory.Load(new ZPackage(data));m_loading=false;UpdateRows();return true;}
 void OnDestroyed(){if(!m_nview.IsOwner())return;if(m_destroyedLootPrefab!=null){DropAllItems(m_destroyedLootPrefab);return;}foreach(var i in m_inventory.GetAllItems())ItemDrop.DropItem(i,0,default,default);m_inventory.RemoveAll();Save();}
}
public partial class WearNTear {
 void RPC_Remove(long sender,bool b){if(m_nview.IsValid()&&m_nview.IsOwner())Destroy();}
 public bool ApplyDamage(float n){var hp=m_nview.GetZDO().GetFloat(ZDOVars.s_health,m_health)-n;m_nview.GetZDO().Set(ZDOVars.s_health,hp);if(hp<=0)Destroy();return true;}
 void Destroy(){m_support=0;m_onDestroyed?.Invoke();}
}
