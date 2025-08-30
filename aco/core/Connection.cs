using System;

namespace gpuaco.aco.core;

public readonly struct Connection(int node1, int node2) : IEquatable<Connection>
{
    public readonly int Node1 = node1;
    public readonly int Node2 = node2;
    
    public bool Equals(Connection other)
    {
        return Node1 == other.Node1 && Node2 == other.Node2;
    }

    public override bool Equals(object? obj)
    {
        return obj is Connection other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Node1, Node2);
    }
}