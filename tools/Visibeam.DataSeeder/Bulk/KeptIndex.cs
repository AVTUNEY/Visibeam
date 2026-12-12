namespace Visibeam.DataSeeder.Bulk;

internal sealed record KeptIndex(string Table, string Name, bool IsConstraint, string Definition)
{
    public string Drop => IsConstraint ? $"alter table {Table} drop constraint {Name}" : $"drop index {Name}";

    public string Create => IsConstraint ? $"alter table {Table} add constraint {Name} {Definition}" : Definition;
}
