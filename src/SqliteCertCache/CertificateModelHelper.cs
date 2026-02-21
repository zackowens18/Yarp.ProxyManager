using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Runtime.ExceptionServices;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Yarp.SqliteCertCache;

/// <summary>
/// Maps the owner of the dns record to the account
/// </summary>
public class AccountOwnerEntity
{
    public required string DnsRecord { get; set; }
    public required string AccountId { get; set; } // Eventually needs to be the key Certes uses AKA PEM
}

/// <summary>
/// The certificates 
/// </summary>

public static class CertificateModelHelper
{
    public static void AddCertificate(this ModelBuilder builder) 
    {
        builder.Entity<CertificateEntity>().ToTable("Certificates");
        builder.Entity<AccountOwnerEntity>().ToTable("AccountOwner");
    }
}

