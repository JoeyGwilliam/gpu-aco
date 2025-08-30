namespace gpuaco.aco.core;

public static class ConnectionUtils
{
    public static Connection[] FlattenConnections(Connection[][] jaggedConnections)
    {
        int totalLength = 0;
        foreach (Connection[] innerArray in jaggedConnections)
            totalLength += innerArray.Length;

        Connection[] flatArray = new Connection[totalLength];
        int index = 0;

        foreach (Connection[] innerArray in jaggedConnections)
        {
            foreach (Connection connection in innerArray)
            {
                flatArray[index++] = connection;
            }
        }

        return flatArray;
    }
}