using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BusyBees;

/// <summary>A fixed list of texts. Two lists with the same texts are equal.</summary>
sealed class Lines(IEnumerable<string> texts) : ReadOnlyCollection<string>(texts.ToList()), IEquatable<Lines>
{
    public static readonly Lines None = new(Array.Empty<string>());

    public bool Equals(Lines? other) => other != null && this.SequenceEqual(other);
    public override bool Equals(object? other) => Equals(other as Lines);
    public override int GetHashCode() => Count;
}
