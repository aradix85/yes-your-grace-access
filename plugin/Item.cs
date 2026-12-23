// What one step through a list says, and the object of the window it comes from.
namespace YesYourGraceAccess
{
    internal sealed class Item
    {
        public Item(Part part, string text)
        {
            Part = part;
            Text = text;
        }

        public Part Part { get; }

        public string Text { get; }
    }
}
