using System.IO.Compression;
using System.Text;

using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class EntraPrivilegedMfaPackageContextLoaderTests
{
    [Fact]
    public void Load_marks_companions_collected_when_zip_entries_exist()
    {
        byte[] zip = BuildZip(
            ("directory-role-assignments.json", "[]"),
            ("conditional-access-policies.json", "[]"));

        EntraPrivilegedMfaPackageContext context = EntraPrivilegedMfaPackageContextLoader.Load(zip);

        context.DirectoryRoleAssignmentsCollected.Should().BeTrue();
        context.ConditionalAccessPoliciesCollected.Should().BeTrue();
        context.ConditionalAccessPoliciesJson.Should().Be("[]");
    }

    [Fact]
    public void Load_treats_missing_conditional_access_as_not_collected()
    {
        byte[] zip = BuildZip(("directory-role-assignments.json", "[]"));

        EntraPrivilegedMfaPackageContext context = EntraPrivilegedMfaPackageContextLoader.Load(zip);

        context.DirectoryRoleAssignmentsCollected.Should().BeTrue();
        context.ConditionalAccessPoliciesCollected.Should().BeFalse();
        context.ConditionalAccessPoliciesJson.Should().BeNull();
    }

    private static byte[] BuildZip(params (string Name, string Content)[] entries)
    {
        using MemoryStream zipStream = new();

        using (ZipArchive archive = new(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach ((string name, string content) in entries)
            {
                ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);

                using Stream entryStream = entry.Open();

                entryStream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return zipStream.ToArray();
    }
}