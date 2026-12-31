using Chd.Mapping.Abstractions;

namespace Chd.UnitTest.Mapping;

[MapTo(typeof(CollectionEntity))]
public partial class CollectionDto
{
    public string Name { get; set; } = "";
    public int[] Ids { get; set; } = Array.Empty<int>();
    public int[]? OptionalIds { get; set; }
    public int[] SameArray { get; set; } = Array.Empty<int>();
    public List<string> Tags { get; set; } = new();
}

public partial class CollectionEntity
{
    public string Name { get; set; } = "";
    public List<int> Ids { get; set; } = new();
    public List<int>? OptionalIds { get; set; }
    public int[] SameArray { get; set; } = Array.Empty<int>();
    public List<string> Tags { get; set; } = new();
}

public class CollectionMappingTests
{
    [Fact]
    public void Array_Should_Map_To_List()
    {
        var dto = new CollectionDto { Ids = new[] { 1, 2, 3 } };

        CollectionEntity entity = dto;

        Assert.Equal(new[] { 1, 2, 3 }, entity.Ids);
    }

    [Fact]
    public void List_Should_Map_To_Array()
    {
        var entity = new CollectionEntity { Ids = new List<int> { 4, 5 } };

        CollectionDto dto = entity;

        Assert.Equal(new[] { 4, 5 }, dto.Ids);
    }

    [Fact]
    public void Null_Collections_Should_Remain_Null()
    {
        CollectionEntity entity = new CollectionDto();
        CollectionDto dto = new CollectionEntity();

        Assert.Null(entity.OptionalIds);
        Assert.Null(dto.OptionalIds);
    }

    [Fact]
    public void Directly_Assignable_Properties_Should_Be_Copied()
    {
        var dto = new CollectionDto
        {
            Name = "test",
            SameArray = new[] { 7, 8 },
            Tags = new List<string> { "a", "b" }
        };

        CollectionEntity entity = dto;

        Assert.Equal("test", entity.Name);
        Assert.Same(dto.SameArray, entity.SameArray);
        Assert.Same(dto.Tags, entity.Tags);
    }
}
