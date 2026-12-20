# CarWash Hub: live address, DNS and certificate

The live site is <https://carwash.cloudroute-jo.com> (since 2026-12-18). The host's temporary address
still opens the same site. No credentials belong on this page.

## How it fits together

| Part | Where | Value |
|---|---|---|
| Domain `cloudroute-jo.com` | Hostinger (hPanel) | Its nameservers stay at Hostinger |
| DNS record | Hostinger → Domains → cloudroute-jo.com → DNS | Type `A`, name `carwash`, value `204.188.228.35`, TTL 14400 |
| Site | SmarterASP.NET → site1 → Domains | `carwash.cloudroute-jo.com` |
| Certificate | SmarterASP.NET → site1 → SSL | Free Let's Encrypt certificate for `carwash.cloudroute-jo.com` |

- The app redirects `http://` to `https://`, so an expired certificate makes this address unusable
  for the dashboard and for any machine that uses it. The temporary address has its own certificate.
- `cloudroute-jo.com` itself and `www` point at the same server since 2026-12-20, but at the public
  website's own site, with its own certificate (see [public-site.md](public-site.md#certificate)),
  not at this one.
- If SmarterASP ever moves the site to another server, its IP address changes. Look up the temporary
  address's new IP and update the `A` record at Hostinger.

## Certificate

- **Expires 2027-03-18.** Let's Encrypt certificates last 90 days. It isn't confirmed that SmarterASP
  renews this one by itself, so check it before that date.
- It chains to **ISRG Root X1**, the same root as the temporary address, so a machine whose firmware
  trusts that root can use either address (see
  [esp32-device-contract.md](esp32-device-contract.md)).

### Check the expiry date (PowerShell)

```powershell
$h='carwash.cloudroute-jo.com'; $c=[Net.Sockets.TcpClient]::new($h,443); $s=[Net.Security.SslStream]::new($c.GetStream(),$false,{$true}); $s.AuthenticateAsClient($h); $x=[Security.Cryptography.X509Certificates.X509Certificate2]$s.RemoteCertificate; "{0} | expires {1:yyyy-MM-dd}" -f $x.Subject,$x.NotAfter; $c.Dispose()
```

### Renew it

1. In the SmarterASP.NET panel, open **Websites → site1 → SSL**.
2. Click **Request Free SSL** and choose `carwash.cloudroute-jo.com`. The temporary address is
   preselected, so change the selection.
3. Click **Request Free SSL** and wait. It took about 3 minutes the first time.
4. Run the check above, and update the expiry date on this page.

The request fails if the `A` record no longer points at the site's server.

## Still to do

- Set `Dashboard:PublicBaseUrl` to `https://carwash.cloudroute-jo.com` in the server's
  `appsettings.Production.json`, so that QR stickers point at the new address. On 2026-12-20 it was
  still the temporary address. Stickers already printed keep working while the temporary address does.
- Point the machines' firmware at the new address when convenient.
