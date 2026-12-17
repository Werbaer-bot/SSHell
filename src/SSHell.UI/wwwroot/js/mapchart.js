window.drawMapChart = (attackJson) => {
    const attacks = JSON.parse(attackJson);

    if (!window.am5 || !window.am5map || !window.am5geodata_worldLow || !window.am5themes_Animated) {
        document.getElementById("chartdiv").textContent = "Map unavailable. Check your connection to the amCharts CDN.";
        return;
    }
    window.sshellMap?.dispose();
    const secondaryColor = am5.color(0xfabb17);
    const appbarBackgroundColor = am5.color(0xe20031); // Country borders
    const white = am5.color(0xffffff);
    const attackColor = am5.color(0xff0000); // Red for attack origin countries

    // Extract unique uppercase ISO country codes from attacks
    const attackCountryCodes = [...new Set(attacks.map(a => a.CountryCode?.toUpperCase()).filter(Boolean))];

    // Create root element
    var root = window.sshellMap = am5.Root.new("chartdiv");

    // Set themes
    root.setThemes([am5themes_Animated.new(root)]);

    // Create map chart
    var chart = root.container.children.push(
        am5map.MapChart.new(root, {
            projection: am5map.geoMercator()
        })
    );

    // Create world map polygons
    var polygonSeries = chart.series.push(
        am5map.MapPolygonSeries.new(root, {
            geoJSON: am5geodata_worldLow,
            exclude: ["AQ"],
            stroke: appbarBackgroundColor,
            strokeWidth: 1
        })
    );

    polygonSeries.mapPolygons.template.setAll({
        interactive: true,
    });

    // Color the countries with attacks
    polygonSeries.mapPolygons.template.adapters.add("fill", function (fill, target) {
        const countryId = target.dataItem.dataContext.id;
        if (attackCountryCodes.includes(countryId)) {
            return attackColor;
        }
        return white;
    });

    // Optional: zoom to active regions (e.g., top 2)
    polygonSeries.events.on("datavalidated", function () {
        var zoomTargets = attackCountryCodes.slice(0, 2); // Limit to first 2 for zoom
        var zoomDataItems = zoomTargets.map(id => polygonSeries.getDataItemById(id)).filter(Boolean);
        if (zoomDataItems.length) {
            polygonSeries.zoomToDataItems(zoomDataItems);
        }
    });

    // Add city markers
    var pointSeries = chart.series.push(
        am5map.MapPointSeries.new(root, {})
    );

    pointSeries.bullets.push(function () {
        var circle = am5.Circle.new(root, {
            radius: 10,
            fill: secondaryColor,
            tooltipText: "{name}"
        });

        return am5.Bullet.new(root, {
            sprite: circle
        });
    });

    attacks.forEach(attack => {
        pointSeries.data.push({
            geometry: {
                type: "Point",
                coordinates: [attack.Lon, attack.Lat]
            },
            name: attack.City
        });
    });

    chart.appear(500, 100);
};

