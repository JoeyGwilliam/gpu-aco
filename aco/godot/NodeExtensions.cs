using Godot;

public static class NodeExtensions
{
    /// <summary>
    /// Ensures a child of type T exists under the node. If none exists, creates one, names it, and adds it as a child.
    /// </summary>
    /// <typeparam name="T">The type of Node to find or create.</typeparam>
    /// <param name="parent">The node under which to search/add the child.</param>
    /// <param name="childName">Optional name to assign to the child if created.</param>
    /// <returns>The existing or newly created child of type T.</returns>
    public static T EnsureChild<T>(this Node parent, string? childName = null) where T : Node, new()
    {
        foreach (Node child in parent.GetChildren())
        {
            if (child is T existingChild)
            {
                return existingChild;
            }
        }

        var newChild = new T();
        if (!string.IsNullOrEmpty(childName))
        {
            newChild.Name = childName;
        }
        parent.AddChild(newChild);
        return newChild;
    }
}