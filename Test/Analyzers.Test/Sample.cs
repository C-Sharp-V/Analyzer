namespace CSharpV.Analyzers.Test;

internal static class Sample
{
    public static T CreateNull<T>()
        where T : class
    {
        T[] Holder = new T[1];
        return Holder[0];
    }
}
