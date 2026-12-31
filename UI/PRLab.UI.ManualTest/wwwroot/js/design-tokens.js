export function resolveColors(element, names) {
    const style = getComputedStyle(element);
    return Object.fromEntries(names.map(name => [name, style.getPropertyValue(name).trim()]));
}
