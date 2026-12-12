using StudentProjectManagement.Services;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class InstitutionalEmailPolicyTests
{
    [Theory]
    [InlineData("student@eiu.edu.vn")]
    [InlineData("STUDENT@EIU.EDU.VN")]
    [InlineData("student.name+cpms@eiu.edu.vn")]
    public void IsEiuEmail_AcceptsExactInstitutionDomain(string email)
    {
        Assert.True(InstitutionalEmailPolicy.IsEiuEmail(email));
    }

    [Theory]
    [InlineData("student@gmail.com")]
    [InlineData("student@sub.eiu.edu.vn")]
    [InlineData("student@eiu.edu.vn.evil.com")]
    [InlineData("student@eiu.edu.vn.")]
    [InlineData("@eiu.edu.vn")]
    [InlineData("student@wrong@eiu.edu.vn")]
    [InlineData("   ")]
    public void IsEiuEmail_RejectsOtherOrMalformedDomains(string email)
    {
        Assert.False(InstitutionalEmailPolicy.IsEiuEmail(email));
    }
}
