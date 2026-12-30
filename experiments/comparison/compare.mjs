// Runs Artistoo from the starting tissues of a Morphogenesis result and compares the two.
// Usage: node compare.mjs <artistoo-cjs.js> <result.json>
import { createRequire } from "node:module"
import { readFileSync } from "node:fs"
import { resolve } from "node:path"

const require = createRequire(import.meta.url)
const Artistoo = require(resolve(process.argv[2]))
const result = JSON.parse(readFileSync(process.argv[3], "utf8"))
const manifest = result.manifest
const width = manifest.gridWidth
const height = manifest.gridHeight
const vonNeumann = [[1, 0], [-1, 0], [0, 1], [0, -1]]
const halfMoore = [[1, 0], [0, 1], [1, 1], [1, -1]]

assertEqual(
	[manifest.boundaryMode, manifest.copyNeighbourhood, manifest.contactCouplingNeighbourhood,
		manifest.perimeterNeighbourhood, manifest.connectivityAdjacency],
	["periodic", "vonNeumann", "moore", "moore", "vonNeumann"], "manifest conventions")

// Morphogenesis keeps every cell in one piece under von Neumann adjacency and never deletes a cell.
class MatchedConnectivity extends Artistoo.HardConstraint {
	confChecker() {}

	fulfilled(source, target, sourceCell, targetCell) {
		if (targetCell === 0) return true
		const starts = [...this.C.grid.neighNeumanni(target)].filter(site => this.C.pixti(site) === targetCell)
		if (starts.length === 0) return false
		if (starts.length === 1) return true
		const seen = new Set([target, starts[0]])
		const pending = [starts[0]]
		while (pending.length > 0) {
			for (const site of this.C.grid.neighNeumanni(pending.pop())) {
				if (!seen.has(site) && this.C.pixti(site) === targetCell) {
					seen.add(site)
					pending.push(site)
				}
			}
		}
		return starts.every(site => seen.has(site))
	}
}

// Artistoo's own time step, but it copies from the four nearest neighbours instead of eight.
class MatchedModel extends Artistoo.CPM {
	timeStep() {
		let elapsed = 0
		while (elapsed < 1) {
			elapsed += 1 / this.borderpixels.length
			const target = this.borderpixels.sample()
			const neighbours = [...this.grid.neighNeumanni(target)]
			const source = neighbours[this.ran(0, neighbours.length - 1)]
			const sourceCell = this.grid.pixti(source)
			const targetCell = this.grid.pixti(target)
			if (targetCell !== sourceCell &&
				this.hard_constraints.every(rule => rule.fulfilled(source, target, sourceCell, targetCell)) &&
				this.docopy(this.deltaH(source, target, sourceCell, targetCell))) {
				this.setpixi(target, sourceCell)
			}
		}
		this.time++
	}
}

function createModel(Model, snapshot, seed) {
	const { mechanics, contactEnergies } = manifest
	const perKind = value => manifest.cellTypes.map(type => type.typeId === 0 ? 0 : value)
	const model = new Model([width, height], { T: manifest.fluctuationAmplitude, torus: [true, true], seed })
	model.add(new Artistoo.Adhesion({ J: contactEnergies }))
	model.add(new Artistoo.VolumeConstraint({
		LAMBDA_V: perKind(mechanics.areaStiffness), V: perKind(mechanics.targetArea) }))
	model.add(new Artistoo.PerimeterConstraint({
		LAMBDA_P: perKind(mechanics.perimeterStiffness), P: perKind(mechanics.targetPerimeter) }))
	for (const cell of snapshot.cells) assertEqual(model.makeNewCellID(cell.cellTypeId), cell.cellId, "cell ID")
	snapshot.cellIds.forEach((cell, site) => model.setpix([site % width, Math.floor(site / width)], cell))
	model.accepted = 0
	model.post_setpix_listeners.push(() => model.accepted++)
	return model
}

function measure(model) {
	let unlike = 0, contacts = 0, medium = 0
	for (let y = 0; y < height; y++) {
		for (let x = 0; x < width; x++) {
			const cell = model.pixt([x, y])
			for (const [dx, dy] of halfMoore) {
				const other = model.pixt([(x + dx) % width, (y + dy + height) % height])
				if (cell === other) continue
				if (cell === 0 || other === 0) medium++
				else {
					contacts++
					if (model.cellKind(cell) !== model.cellKind(other)) unlike++
				}
			}
		}
	}
	const cells = Object.keys(model.cellvolume).map(Number).filter(cell => cell > 0)
	const perimeters = model.getConstraint("PerimeterConstraint").cellperimeters
	return {
		"Unlike-cell contact fraction": unlike / contacts,
		"Cell-cell contacts": contacts,
		"Cell-medium contacts": medium,
		"Mean cell area": cells.reduce((sum, cell) => sum + model.getVolume(cell), 0) / cells.length,
		"Mean cell perimeter": cells.reduce((sum, cell) => sum + perimeters[cell], 0) / cells.length
	}
}

const fromMetrics = metrics => ({
	"Unlike-cell contact fraction": metrics.heterotypicInterfaceFraction,
	"Cell-cell contacts": metrics.totalCellCellInterfaceCount,
	"Cell-medium contacts": metrics.mediumInterfacesByType.reduce((sum, type) => sum + type.count, 0),
	"Mean cell area": metrics.meanCellArea,
	"Mean cell perimeter": metrics.meanCellPerimeter
})

// Both programs must measure the same lattice identically, or the comparison means nothing.
function checkMeasurements() {
	let checked = 0
	for (const replicate of result.replicates) {
		for (const snapshot of replicate.snapshots) {
			const model = createModel(Artistoo.CPM, snapshot, 1)
			const sample = replicate.samples.find(candidate => candidate.mcs === snapshot.mcs)
			assertEqual(measure(model), fromMetrics(sample.metrics), "measurements")
			const perimeters = model.getConstraint("PerimeterConstraint").cellperimeters
			for (const cell of snapshot.cells) {
				assertEqual([model.getVolume(cell.cellId), perimeters[cell.cellId]], [cell.area, cell.perimeter], "cell")
			}
			checked++
		}
	}
	return checked
}

function simulate(Model, addConnectivity, offset) {
	return result.replicates.map((replicate, index) => {
		const model = createModel(Model, replicate.snapshots[0], offset + index)
		addConnectivity(model)
		const samples = new Map()
		for (let mcs = 1; mcs <= manifest.mcsCount; mcs++) {
			model.timeStep()
			if (mcs % manifest.measurements.everyMcs === 0) samples.set(mcs, measure(model))
		}
		if (model.accepted === 0) throw new Error("Artistoo accepted no copies.")
		return { samples, accepted: model.accepted }
	})
}

// Every pair of runs shares a starting tissue, so the comparison uses the differences between pairs.
function compare(ours, theirs) {
	const mean = values => values.reduce((sum, value) => sum + value, 0) / values.length
	const differences = ours.map((value, index) => value - theirs[index])
	const centre = mean(differences)
	const variance = differences.reduce((sum, value) => sum + (value - centre) ** 2, 0) / (differences.length - 1)
	return { ours: mean(ours), theirs: mean(theirs), difference: centre, error: Math.sqrt(variance / differences.length) }
}

function report(title, runs) {
	console.log(`\n${title}\n`)
	console.log("| Measurement | MCS | Morphogenesis | Artistoo | Difference | Standard error | Ratio |")
	console.log("| --- | ---: | ---: | ---: | ---: | ---: | ---: |")
	const row = (name, mcs, values) => console.log(`| ${name} | ${mcs} | ${format(values.ours)} | ${format(values.theirs)} | ${format(values.difference)} | ${format(values.error)} | ${(values.difference / values.error).toFixed(1)} |`)
	for (const name of Object.keys(runs[0].samples.get(manifest.mcsCount))) {
		for (const mcs of [10, 40, 80]) {
			row(name, mcs, compare(
				result.replicates.map(replicate => fromMetrics(replicate.samples.find(sample => sample.mcs === mcs).metrics)[name]),
				runs.map(run => run.samples.get(mcs)[name])))
		}
	}
	row("Accepted copies", manifest.mcsCount, compare(
		result.replicates.map(replicate => replicate.acceptedAttemptCount), runs.map(run => run.accepted)))
}

function format(value) {
	return Math.abs(value) >= 1000 ? value.toFixed(1) : value.toPrecision(4)
}

function assertEqual(actual, expected, name) {
	if (JSON.stringify(actual) !== JSON.stringify(expected)) {
		throw new Error(`Different ${name}: ${JSON.stringify(actual)} and ${JSON.stringify(expected)}`)
	}
}

console.log(`## ${manifest.name}`)
console.log(`\n${checkMeasurements()} lattices measured identically by both programs. ${result.replicates.length} pairs of runs.`)
report("Same rules", simulate(MatchedModel, model => model.add(new MatchedConnectivity({})), 1000))
report("Artistoo's own copy and connectivity rules", simulate(
	Artistoo.CPM,
	model => model.add(new Artistoo.ConnectivityConstraint({ CONNECTED: manifest.cellTypes.map(type => type.typeId !== 0) })),
	500000))
