namespace SaveSystem
{
    /// <summary>
    /// Turns save data into text and back. The file service does not care which format: the Unity layer plugs in
    /// JsonUtility (see JsonUtilitySerializer), another engine can plug in its own.
    /// </summary>
    public interface ISerializer
    {
        string Serialize<T>(T value);
        T Deserialize<T>(string text);
    }
}
