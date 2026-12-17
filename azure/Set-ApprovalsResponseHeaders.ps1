[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $ApimResourceGroup,

    [Parameter(Mandatory)]
    [string] $InstanceName
)

$ErrorActionPreference = 'Stop'

# The shared import uses the Swagger title and version as the API ID.
$apiId = 'ApprovalsOuterApi-v1'
$context = New-AzApiManagementContext -ResourceGroupName $ApimResourceGroup -ServiceName $InstanceName
[xml] $policy = Get-AzApiManagementPolicy -Context $context -ApiId $apiId -Format xml
$originalPolicy = $policy.OuterXml

$headers = [ordered]@{
    'X-Content-Type-Options'    = 'nosniff'
    'Content-Security-Policy'   = "default-src 'none'; frame-ancestors 'none'"
    'X-Frame-Options'           = 'DENY'
    'Referrer-Policy'           = 'no-referrer'
    'Permissions-Policy'        = 'camera=(), microphone=(), geolocation=()'
    'Strict-Transport-Security' = 'max-age=31536000; includeSubDomains'
    'Request-Context'           = $null
}

foreach ($sectionName in 'outbound', 'on-error') {
    $section = $policy.SelectSingleNode("/policies/$sectionName")
    if (!$section -or !$section.SelectSingleNode('base')) {
        throw "Missing inherited $sectionName policy for $apiId."
    }

    # Apply these after the inherited policies, keeping authentication and unrelated rules intact.
    foreach ($existing in $section.SelectNodes('set-header')) {
        if ($headers.Contains($existing.GetAttribute('name'))) {
            [void] $section.RemoveChild($existing)
        }
    }

    foreach ($header in $headers.GetEnumerator()) {
        $rule = $policy.CreateElement('set-header')
        $rule.SetAttribute('name', $header.Key)
        if ($null -eq $header.Value) {
            $rule.SetAttribute('exists-action', 'delete')
        } else {
            $rule.SetAttribute('exists-action', 'override')
            $value = $policy.CreateElement('value')
            $value.InnerText = $header.Value
            [void] $rule.AppendChild($value)
        }
        [void] $section.AppendChild($rule)
    }
}

if ($policy.OuterXml -cne $originalPolicy) {
    Set-AzApiManagementPolicy -Context $context -ApiId $apiId -Policy $policy.OuterXml
}
