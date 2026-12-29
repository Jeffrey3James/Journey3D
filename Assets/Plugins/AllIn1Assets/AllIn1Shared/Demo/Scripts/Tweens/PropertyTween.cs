using UnityEngine;

namespace AllIn1Assets
{
	//Unity already saves propertyName through the derived tweens; the attribute answers Unity 6.7's serialization analyzer (UAC1002)
	[System.Serializable]
	public class PropertyTween
	{
		protected int propID;
		protected Material mat;
		protected float currentValue;

		[SerializeField] protected string propertyName;

		public virtual void Init(Material mat)
		{
			this.mat = mat;
			propID = Shader.PropertyToID(propertyName);
		}

		public virtual void Update(float deltaTime)
		{
			Tween(deltaTime);
			UpdateMaterial();
		}

		protected virtual void Tween(float deltaTime)
		{

		}

		private void UpdateMaterial()
		{
			mat.SetFloat(propID, currentValue);
		}
	}
}