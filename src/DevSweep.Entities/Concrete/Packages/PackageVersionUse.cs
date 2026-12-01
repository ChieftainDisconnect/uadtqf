// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Packages;

public sealed record PackageVersionUse(string Version, int ProjectCount) : IEntity;
