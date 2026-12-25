# lumia-server
Small web server for a Lumia 830 on Windows 10 Mobile (port 8080). Use it on a trusted home network only.
The build runs on GitHub Actions; install the `LumiaServer-ARM32` artifact through Windows Device Portal.

## Internet access
`relay/` is a Cloudflare Worker. Set its secret `RELAY_KEY` to the key shown by "Show relay key" on the phone.
