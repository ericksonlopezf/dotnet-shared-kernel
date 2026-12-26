// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase;

using System.Threading.Tasks;

public interface ILevel
{
    int Number { get; }
    string Title { get; }
    ValueTask ExecuteAsync();
}
