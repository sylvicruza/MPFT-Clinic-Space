const form = document.querySelector(".request-form");
const region = document.getElementById("RegionId");
const site = document.getElementById("SiteId");
const building = document.getElementById("BuildingId");
const fallback = document.getElementById("update-locations");
const status = document.getElementById("location-status");
const submit = document.getElementById("submit-request");
let activeLookup;

fallback.hidden = true;
site.disabled = !region.value;
building.disabled = !site.value;
document.getElementById("request-errors")?.focus();

function clear(select) {
    select.options.length = 1;
    select.value = "";
    select.disabled = true;
}

async function updateOptions(select, resource, parameter, value, label) {
    // A changed selection makes the previous lookup stale.
    activeLookup?.abort();
    if (!value) {
        status.textContent = "";
        submit.disabled = false;
        return;
    }

    const controller = new AbortController();
    activeLookup = controller;
    const url = new URL(resource, window.location.origin);
    url.searchParams.set(parameter, value);
    submit.disabled = true;
    status.textContent = "Loading " + label + "…";
    fallback.hidden = true;
    try {
        const response = await fetch(url, { signal: controller.signal });
        if (!response.ok) throw new Error("Location lookup failed");
        const options = await response.json();
        if (controller.signal.aborted) return;
        for (const option of options) select.add(new Option(option.name, option.id));
        select.disabled = options.length === 0;
        status.textContent = options.length ? "" : "No " + label + " available.";
    } catch {
        if (controller.signal.aborted) return;
        fallback.hidden = false;
        status.textContent = "Could not load " + label + ". Use Update location options to try again.";
    } finally {
        if (!controller.signal.aborted) submit.disabled = false;
    }
}

region.addEventListener("change", () => {
    clear(site);
    clear(building);
    updateOptions(site, form.dataset.sitesUrl, "regionId", region.value, "sites");
});

site.addEventListener("change", () => {
    clear(building);
    updateOptions(building, form.dataset.buildingsUrl, "siteId", site.value, "buildings");
});
