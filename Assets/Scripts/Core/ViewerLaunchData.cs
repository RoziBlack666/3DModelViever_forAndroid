public static class ViewerLaunchData
{
    public static string SelectedModelId { get; private set; }

    public static void SetModel(string modelId)
    {
        SelectedModelId = modelId;
    }

    public static string ConsumeModelId()
    {
        string id = SelectedModelId;
        SelectedModelId = null;
        return id;
    }

    public static void Clear()
    {
        SelectedModelId = null;
    }
}
