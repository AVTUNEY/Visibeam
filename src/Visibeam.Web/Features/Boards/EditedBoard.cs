using System.Collections.Immutable;
using Visibeam.Components.Arranging;
using Visibeam.Domain.Boards;

namespace Visibeam.Web.Features.Boards;

public sealed class EditedBoard(BoardLayout stored)
{
    private readonly Stack<ImmutableArray<BoardPart>> _before = [];

    public ImmutableArray<BoardPart> Parts { get; private set; } = [.. stored.Parts];

    public bool CanUndo => _before.Count > 0;

    public bool IsChanged => !Parts.SequenceEqual(stored.Parts);

    public bool IsFull => Parts.Length >= BoardLayout.MostParts;

    public BoardLayout Layout => new() { Parts = Parts };

    public BoardPart? Find(Guid id) => Parts.FirstOrDefault(part => part.Id == id);

    public void Put(BoardPart part) => Change(Find(part.Id) is { } known ? Parts.Replace(known, part) : Parts.Add(part));

    public void Remove(Guid id) => Change(Parts.RemoveAll(part => part.Id == id));

    public void Move(ArrangeMove move) => Change(ArrangeOrder.Move(Parts, part => part.Id == move.Id, move.To));

    public void Fill(BoardLayout layout) => Change([.. layout.Parts]);

    public void Undo() => Parts = _before.TryPop(out var before) ? before : Parts;

    private void Change(ImmutableArray<BoardPart> parts)
    {
        if (!parts.SequenceEqual(Parts))
        {
            _before.Push(Parts);
            Parts = parts;
        }
    }
}
