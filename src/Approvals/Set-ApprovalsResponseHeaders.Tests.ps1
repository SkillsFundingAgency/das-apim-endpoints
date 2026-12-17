Describe 'Approvals gateway response headers' {
    BeforeEach {
        $scriptPath = Join-Path $PSScriptRoot '../../azure/Set-ApprovalsResponseHeaders.ps1'
        $arguments = @{ ApimResourceGroup = 'test-group'; InstanceName = 'test-gateway' }
        $gateway = @{
            Updates = 0
            Policy = @"
<policies>
  <inbound>
    <base />
    <set-header name="X-Forwarded-Authorization" exists-action="override"><value>@(context.Request.Headers.FirstOrDefault(x=&gt;x.Key=="Authorization").Value?.FirstOrDefault())</value></set-header>
    <authentication-managed-identity resource="urn:approvals" />
  </inbound>
  <backend><base /></backend>
  <outbound>
    <base />
    <set-header name="X-Other" exists-action="override"><value>unchanged</value></set-header>
    <set-header name="x-frame-options" exists-action="override"><value>SAMEORIGIN</value></set-header>
  </outbound>
  <on-error><base /></on-error>
</policies>
"@
        }

        # Exercise the deployment script without loading an Azure module or opening a connection.
        function New-AzApiManagementContext { param($ResourceGroupName, $ServiceName) return $gateway }
        function Get-AzApiManagementPolicy { param($Context, $ApiId, $Format) return $Context.Policy }
        function Set-AzApiManagementPolicy {
            param($Context, $ApiId, $Policy)
            $Context.ApiId = $ApiId
            $Context.Policy = $Policy
            $Context.Updates++
        }
    }

    It 'sets each header once on success and error responses and removes Request-Context' {
        & $scriptPath @arguments
        & $scriptPath @arguments

        $gateway.ApiId | Should -Be 'ApprovalsOuterApi-v1'
        $gateway.Updates | Should -Be 1
        $policy = [xml] $gateway.Policy
        foreach ($section in 'outbound', 'on-error') {
            $node = $policy.SelectSingleNode("/policies/$section")
            $node.FirstChild.LocalName | Should -Be 'base'
            $headers = @{}
            foreach ($rule in $node.SelectNodes('set-header')) {
                $headers.Add($rule.GetAttribute('name'), $rule)
            }
            $headers['X-Content-Type-Options'].value | Should -Be 'nosniff'
            $headers['X-Frame-Options'].value | Should -Be 'DENY'
            $headers['Referrer-Policy'].value | Should -Be 'no-referrer'
            $headers['Content-Security-Policy'].value | Should -Be "default-src 'none'; frame-ancestors 'none'"
            $headers['Permissions-Policy'].value | Should -Be 'camera=(), microphone=(), geolocation=()'
            $headers['Strict-Transport-Security'].value | Should -Be 'max-age=31536000; includeSubDomains'
            $headers['Request-Context'].'exists-action' | Should -Be 'delete'
        }
    }

    It 'keeps authentication, forwarding and unrelated policy rules unchanged' {
        $before = [xml] $gateway.Policy
        & $scriptPath @arguments
        $after = [xml] $gateway.Policy

        foreach ($path in '/policies/inbound', '/policies/backend', '/policies/outbound/set-header[@name="X-Other"]') {
            $after.SelectSingleNode($path).OuterXml | Should -Be $before.SelectSingleNode($path).OuterXml
        }
    }

    It 'leaves the gateway alone when an inherited policy is missing' {
        $gateway.Policy = '<policies><outbound><base /></outbound><on-error /></policies>'
        { & $scriptPath @arguments } | Should -Throw
        $gateway.Updates | Should -Be 0
    }
}
