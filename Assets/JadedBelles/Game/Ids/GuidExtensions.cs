using System;

public static class GuidExtensions
{
    public static SerializableGuid ToSerializableGuid(this Guid systemGuid) { return new SerializableGuid(systemGuid); }

    public static Guid ToSystemGuid(this SerializableGuid serializableGuid) { return serializableGuid.ToGuid(); }
}
