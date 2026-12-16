# Ikehack · Fusion 360 · dimensions locales pilotées en millimètres.
# Les occurrences gardent leur placement initial. Recontrôler les interfaces après édition.
import json
import traceback
import adsk.core as core
import adsk.fusion as fusion

PANELS = json.loads('__IKEHACK_DATA__')


def point(v):
    return core.Point3D.create(*(n / 10 for n in v))


def expression(text):
    return core.ValueInput.createByString(text)


def distance(sketch, a, b, horizontal, formula):
    orientation = fusion.DimensionOrientations
    axis = (orientation.HorizontalDimensionOrientation if horizontal
            else orientation.VerticalDimensionOrientation)
    place = core.Point3D.create(b.geometry.x + 0.6, b.geometry.y + 0.6, 0)
    dim = sketch.sketchDimensions.addDistanceDimension(a, b, axis, place)
    dim.parameter.expression = formula


def extrude(component, sketch, length, cut=False, reverse=False):
    ops, dirs = fusion.FeatureOperations, fusion.ExtentDirections
    features = component.features.extrudeFeatures
    feature = features.createInput(sketch.profiles.item(0),
        ops.CutFeatureOperation if cut else ops.NewBodyFeatureOperation)
    extent = fusion.DistanceExtentDefinition.create(expression(length))
    direction = dirs.NegativeExtentDirection if reverse else dirs.PositiveExtentDirection
    if not feature.setOneSideExtent(extent, direction):
        raise RuntimeError("Extrusion impossible")
    return features.add(feature)


def build(design, panel, rank):
    root = design.rootComponent
    size, pos = panel['size'], panel['pos']
    origin = [v - s/2 for v, s in zip(pos, size)]
    tr = core.Matrix3D.create()
    vec = core.Vector3D.create
    tr.setWithCoordinateSystem(point([origin[0], -origin[2], origin[1]]),
                               vec(1, 0, 0), vec(0, 0, 1), vec(0, -1, 0))
    comp = root.occurrences.addNewComponent(tr).component
    comp.name = panel['name']
    prefix = 'IK_%03d_' % rank

    def parameter(suffix, value):
        name = prefix + suffix
        design.userParameters.add(name, expression('%g mm' % value), 'mm', comp.name)
        return name

    dims = [parameter(axis, v) for axis, v in zip('XYZ', size)]
    sketch = comp.sketches.add(comp.xYConstructionPlane)
    lines = sketch.sketchCurves.sketchLines.addTwoPointRectangle(
        sketch.originPoint, point([size[0], size[1], 0]))
    for i in range(2):
        line = lines.item(i)
        a, b = line.startSketchPoint, line.endSketchPoint
        horizontal = abs(a.geometry.x - b.geometry.x) > abs(a.geometry.y - b.geometry.y)
        distance(sketch, a, b, horizontal, dims[0 if horizontal else 1])
    extrude(comp, sketch, dims[2]).bodies.item(0).name = comp.name

    planes = (comp.yZConstructionPlane, comp.xZConstructionPlane, comp.xYConstructionPlane)
    cache = {}
    for j, hole in enumerate(panel['holes']):
        normal = hole['n']
        axis = next(k for k, v in enumerate(normal) if v)
        sign = normal[axis]
        plane = planes[axis]
        if sign > 0:
            if axis not in cache:
                offset = comp.constructionPlanes.createInput()
                unit = plane.geometry.normal.asArray()[axis]
                offset.setByOffset(plane, expression(('-' if unit < 0 else '') + dims[axis]))
                cache[axis] = comp.constructionPlanes.add(offset)
                cache[axis].isLightBulbOn = False
            plane = cache[axis]
        sk = comp.sketches.add(plane)
        xyz = [p + s/2 for p, s in zip(hole['p'], size)]
        centre = sk.modelToSketchSpace(point(xyz))
        circle = sk.sketchCurves.sketchCircles.addByCenterRadius(centre, hole['r']/10)
        bore = 'H%03d_' % (j+1)
        for k, vector in enumerate((sk.xDirection, sk.yDirection)):
            local = max(range(3), key=lambda a: abs(vector.asArray()[a]))
            value = xyz[local]
            # Conserver la distance au bord le plus proche lors du redimensionnement.
            if abs(value-size[local]/2) < 0.00001:
                formula = dims[local] + ' / 2'
            elif value > size[local]/2:
                formula = dims[local] + ' - ' + parameter(bore+'UV'[k], size[local]-value)
            else:
                formula = parameter(bore+'UV'[k], value)
            distance(sk, sk.originPoint, circle.centerSketchPoint, k == 0, formula)
        diameter = sk.sketchDimensions.addDiameterDimension(
            circle, core.Point3D.create(centre.x+1, centre.y+1, 0))
        diameter.parameter.expression = parameter(bore+'Dia', 2*hole['r'])
        depth = dims[axis] if hole['depth'] == size[axis] else parameter(bore+'Prof',hole['depth'])
        reverse = sk.xDirection.crossProduct(sk.yDirection).asArray()[axis]*sign > 0
        extrude(comp, sk, depth, True, reverse)


def run(context):
    ui = None
    try:
        app = core.Application.get()
        ui = app.userInterface
        app.documents.add(core.DocumentTypes.FusionDesignDocumentType)
        design = fusion.Design.cast(app.activeProduct)
        design.designType = fusion.DesignTypes.ParametricDesignType
        for rank, panel in enumerate(PANELS, 1):
            build(design, panel, rank)
        design.computeAll()
        app.activeViewport.fit()
        ui.messageBox("Panneaux créés. Vérifiez les jeux et les alignements après modification des cotes.")
    except Exception:
        if ui:
            ui.messageBox(traceback.format_exc())
        else:
            raise
