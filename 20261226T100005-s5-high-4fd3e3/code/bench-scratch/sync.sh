mkdir -p lib; cp ../src/SlackWater.Domain/*.cs lib/
sed -i '' -E 's/private const (int|long|double)/public static \1/' lib/PlanSearch.cs lib/MoveSelector.cs
for c in Release:rel Debug:dbg; do dotnet build bench.csproj -c ${c%%:*} -v q -o out/${c##*:} 2>&1 | grep -E " error " | sort -u | head; done
