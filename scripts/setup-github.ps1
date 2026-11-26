<#
.SYNOPSIS
    Project AstroCore için GitHub Labels, Milestones ve 34 Issue kaydını otomatik kurar.

.DESCRIPTION
    scripts/github-roadmap-data.json dosyasını okuyarak:
    1. 16 profesyonel etiketi (Labels) oluşturur / günceller.
    2. 8 kilometre taşını (Milestones: M0 - M7) oluşturur.
    3. 34 görevi (Issues: #1 - #34) doğru sırayla, etiketleriyle ve Milestone bağlantılarıyla açar.
    Tekrar çalıştırılması güvenlidir (idempotent): var olan Milestone veya Issue'ları tekrar açmaz.

.PARAMETER Repo
    İsteğe bağlı "kullaniciadi/repo-adi" formatında hedef GitHub deposu. Boş bırakılırsa mevcut git remote kullanılır.

.PARAMETER DryRun
    GitHub'a hiçbir istek göndermeden veriyi doğrular ve kurulacak öğelerin özetini ekrana basar.

.EXAMPLE
    .\scripts\setup-github.ps1 -DryRun
    .\scripts\setup-github.ps1
    .\scripts\setup-github.ps1 -Repo "kullanici/project-astrocore"
#>

param(
    [string]$Repo = "",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$DataFile = Join-Path $ScriptDir "github-roadmap-data.json"

if (-not (Test-Path $DataFile)) {
    Write-Error "Veri dosyası bulunamadı: $DataFile"
    exit 1
}

$Roadmap = Get-Content -Path $DataFile -Raw -Encoding UTF8 | ConvertFrom-Json

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Project AstroCore — GitHub Yol Haritası Kurulum Aracı" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host ("Yüklenen Veri: {0} Label | {1} Milestone | {2} Issue" -f $Roadmap.labels.Count, $Roadmap.milestones.Count, $Roadmap.issues.Count) -ForegroundColor Green

if ($DryRun) {
    Write-Host "`n[DRY-RUN MODU] GitHub API çağrısı yapılmadan yapı doğrulandı:`n" -ForegroundColor Yellow
    foreach ($ms in $Roadmap.milestones) {
        $msIssues = @($Roadmap.issues | Where-Object { $_.milestone -eq $ms.code })
        Write-Host ("  * {0} ({1} Issue)" -f $ms.title, $msIssues.Count) -ForegroundColor White
    }
    Write-Host "`nDoğrulama başarılı! Gerçek kurulum için -DryRun olmadan çalıştırın." -ForegroundColor Green
    exit 0
}

# 1. Araç Kontrolleri (git & gh)
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Write-Host "`n[EKSİK ARAÇ] GitHub CLI (gh) kurulu değil!" -ForegroundColor Red
    Write-Host "Kurmak için PowerShell'de şu komutları çalıştırın:" -ForegroundColor Yellow
    Write-Host "  winget install --id Git.Git -e --source winget"
    Write-Host "  winget install --id Git.LFS -e --source winget"
    Write-Host "  winget install --id GitHub.cli -e --source winget"
    Write-Host "Kurulumdan sonra yeni bir terminal açıp 'gh auth login' ile giriş yapın."
    exit 1
}

# 2. Oturum Kontrolü
gh auth status | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Error "GitHub CLI oturumu açık değil. Lütfen önce 'gh auth login' komutunu çalıştırın."
    exit 1
}

# 3. Hedef Repo Tespiti
if ([string]::IsNullOrWhiteSpace($Repo)) {
    $Repo = (gh repo view --json nameWithOwner -q ".nameWithOwner" 2>$null)
}
if ([string]::IsNullOrWhiteSpace($Repo)) {
    Write-Error "Hedef GitHub deposu bulunamadı. Önce 'gh repo create' ile depo oluşturun veya -Repo 'kullanici/repo' parametresi verin."
    exit 1
}

Write-Host "`nHedef GitHub Deposu: $Repo" -ForegroundColor Cyan

# 4. Etiketleri (Labels) Oluştur / Güncelle
Write-Host "`n[1/3] Etiketler (Labels) senkronize ediliyor..." -ForegroundColor Yellow
foreach ($lbl in $Roadmap.labels) {
    gh label create $lbl.name --color $lbl.color --description $lbl.description --repo $Repo --force | Out-Null
    Write-Host "  + Label hazır: $($lbl.name)" -ForegroundColor Gray
}

# 5. Kilometre Taşlarını (Milestones) Oluştur
Write-Host "`n[2/3] Kilometre Taşları (Milestones) kontrol ediliyor..." -ForegroundColor Yellow
$ExistingMilestonesJson = gh api "repos/$Repo/milestones?state=all&per_page=100"
$ExistingMilestones = $ExistingMilestonesJson | ConvertFrom-Json
$MilestoneMap = @{}

foreach ($ms in $Roadmap.milestones) {
    $found = $ExistingMilestones | Where-Object { $_.title -eq $ms.title } | Select-Object -First 1
    if ($null -ne $found) {
        $MilestoneMap[$ms.code] = $found.title
        Write-Host "  = Milestone zaten mevcut: $($ms.title)" -ForegroundColor DarkGray
    }
    else {
        $createdJson = gh api "repos/$Repo/milestones" -X POST -f title="$($ms.title)" -f description="$($ms.description)"
        $created = $createdJson | ConvertFrom-Json
        $MilestoneMap[$ms.code] = $created.title
        Write-Host "  + Milestone oluşturuldu: $($ms.title)" -ForegroundColor Green
    }
}

# 6. Görevleri (Issues) Sırasıyla Oluştur
Write-Host "`n[3/3] Görevler (Issues) oluşturuluyor..." -ForegroundColor Yellow
$ExistingIssuesJson = gh issue list --repo $Repo --state all --limit 200 --json title
$ExistingIssueTitles = @()
if (-not [string]::IsNullOrWhiteSpace($ExistingIssuesJson)) {
    $ExistingIssueTitles = @((ConvertFrom-Json $ExistingIssuesJson) | ForEach-Object { $_.title })
}

foreach ($issue in ($Roadmap.issues | Sort-Object number)) {
    if ($ExistingIssueTitles -contains $issue.title) {
        Write-Host "  = Atlandı (Zaten var): #$($issue.number) $($issue.title)" -ForegroundColor DarkGray
        continue
    }

    $msTitle = $MilestoneMap[$issue.milestone]
    $labelArgs = @()
    foreach ($l in $issue.labels) {
        $labelArgs += "--label"
        $labelArgs += $l
    }

    $TempBodyFile = [System.IO.Path]::GetTempFileName()
    try {
        Set-Content -Path $TempBodyFile -Value $issue.body -Encoding UTF8
        gh issue create --repo $Repo --title $issue.title --body-file $TempBodyFile --milestone $msTitle @labelArgs | Out-Null
        Write-Host "  + Issue açıldı: #$($issue.number) $($issue.title)" -ForegroundColor Green
    }
    finally {
        if (Test-Path $TempBodyFile) { Remove-Item $TempBodyFile -Force }
    }
}

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " Kurulum Tamamlandı! Tüm Label, Milestone ve Issue'lar hazır." -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Cyan
