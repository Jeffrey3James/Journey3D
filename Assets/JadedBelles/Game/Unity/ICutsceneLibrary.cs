namespace GameUnity
{
    /// <summary>A scene bridge that can play cutscenes by id. CutsceneAuthoring uses it to catch a mistyped id.</summary>
    public interface ICutsceneLibrary
    {
        bool Has(string id);
    }
}
