namespace AllIn1Assets.SharedExtensions
{
	//Unity already saves shaderCommandValue through the derived commands; the attribute answers Unity 6.7's serialization analyzer (UAC1002)
	[System.Serializable]
	public abstract class ShaderCommand
	{
		public ShaderCommandValue shaderCommandValue;

		public string GetShaderEntry()
		{
			string res = string.Empty;
			string shaderEntryValue = string.Empty;
			
			switch (shaderCommandValue)
			{
				case ShaderCommandValue.DEFINED_IN_CODE:
					shaderEntryValue = GetShaderEntryValueDefinedInCode();
					break;
				case ShaderCommandValue.DEFINED_IN_PROPERTIES:
					shaderEntryValue = GetShaderEntryValueDefinedInProperties();
					break;
			}

			if (!string.IsNullOrEmpty(shaderEntryValue))
			{
				string format = GetShaderEntryFormat();
				res = string.Format(format, shaderEntryValue);
			}
			
			return res;
		}

		protected abstract string GetShaderEntryFormat();

		protected abstract string GetShaderEntryValueDefinedInProperties();

		protected abstract string GetShaderEntryValueDefinedInCode();

	}
}